using AxiCore.Api;
using AxiHire.API.Services;
using AxiCore.Security;
using AxiCore.Diagnostics;
using AxiCore.Persistence;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure;
using AxiHire.Infrastructure.Data;
using AxiHire.Infrastructure.Seed;
using AxiHire.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<SharedStudentLogin>();
builder.Services.AddHttpClient<GoogleInterviewCalendar>(client => client.Timeout = TimeSpan.FromSeconds(20));
ProductionSecretGuard.Validate(builder.Environment.IsProduction(),
    ("Jwt:Key", builder.Configuration["Jwt:Key"], 48),
    ("IntegrationEvents:ApiKey", builder.Configuration["IntegrationEvents:ApiKey"], 32),
    ("ConnectionStrings:AxiHireDb", builder.Configuration.GetConnectionString("AxiHireDb"), 20),
    ("ConnectionStrings:AxiCoreDb", builder.Configuration.GetConnectionString("AxiCoreDb"), 20),
    ("AI:ApiKey", builder.Configuration.GetValue<bool>("AI:Enabled") ? builder.Configuration["AI:ApiKey"] : "disabled-ai-provider", 16));

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter(level => level >= LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);
builder.Logging.AddAxiCoreEnvironmentLogging(
    builder.Environment.ContentRootPath,
    "AxiHire.API");

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is required.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.HasClaim(claim => claim.Type == "purpose") == true)
                    context.Fail("Purpose-specific tokens cannot authenticate API requests.");
                return Task.CompletedTask;
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
});
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var dataProtectionPath = ResolveDataProtectionKeysPath(builder, "AxiHire.API");

Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("AxiHire.API");

builder.Services.AddDbContext<AxiCoreDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("AxiCoreDb")));

builder.Services.AddAxiHireInfrastructure(builder.Configuration);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Preserve framework loopback defaults and trust only explicitly configured additional proxies.
    foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").GetChildren())
    {
        if (!System.Net.IPAddress.TryParse(proxy.Value, out var address))
            throw new InvalidOperationException("ReverseProxy:KnownProxies must contain valid IP addresses.");
        options.KnownProxies.Add(address);
    }
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AxiHireWeb", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithOrigins(GetAllowedOrigins(
                builder.Configuration,
                "http://localhost:5268",
                "https://localhost:7267",
                "http://localhost:5068"));
    });
});

builder.Services.AddAuthenticationRateLimiting();
builder.Services.AddApiErrorHandling();

var app = builder.Build();
app.MapInterviewCalendar();
app.UseApiErrorHandling();

if (builder.Configuration.GetValue("Database:InitializeOnStartup", true))
using (var scope = app.Services.CreateScope())
{
    var coreContext = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
    var hireContext = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();

    await coreContext.Database.EnsureCreatedAsync();
    await LegacyMigrationAdopter.MigrateAsync(hireContext, "20260821060454_InitialAxiHireSchema", "CandidatePassportSnapshots");
    if (string.Equals(
        builder.Configuration["SeedData:Mode"],
        "Demo",
        StringComparison.OrdinalIgnoreCase))
    {
        await AxiHireSeedData.SeedAsync(hireContext);
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseCors("AxiHireWeb");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapGet("/api/health", () => Results.Ok(new
{
    product = "AxiHire",
    status = "Healthy",
    utc = DateTime.UtcNow
})).AllowAnonymous();

app.MapPost("/api/auth/login", async (
    AxiHireLoginRequestDto request,
    AxiHireDbContext hireContext,
    SharedStudentLogin studentLogin,
    IConfiguration configuration,
    CancellationToken cancellationToken) =>
{
    if (string.Equals(request.Role?.Trim(), "Student", StringComparison.OrdinalIgnoreCase))
    {
        var student = await studentLogin.LoginAsync(request.LoginId, request.Password, cancellationToken);
        return student is null ? Results.Unauthorized() : Results.Ok(ToLoginDto(student, configuration));
    }
    if (!string.Equals(request.Role?.Trim(), "Employer", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(request.Role?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase)) return Results.Unauthorized();
    var credential = await FindCredentialAsync(hireContext, request.LoginId, request.Role, cancellationToken);

    if (credential == null ||
        !credential.IsActive ||
        !AxiHireCredentialHasher.VerifyPassword(
            request.Password,
            credential.PasswordHash,
            credential.PasswordSalt))
    {
        return Results.Unauthorized();
    }

    if (AxiHireCredentialHasher.NeedsRehash(credential.PasswordHash))
        AxiHireCredentialHasher.SetPassword(credential, request.Password);
    credential.LastLoginAt = DateTime.UtcNow;
    await hireContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(ToLoginDto(credential, configuration));
}).AllowAnonymous();

app.MapPost("/api/auth/register-recruiter", async (
    RecruiterRegistrationDto request, AxiHireDbContext db, CancellationToken ct) =>
{
    var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
    if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(request,
        new System.ComponentModel.DataAnnotations.ValidationContext(request), errors, true) ||
        string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.OrganizationName))
        return Results.BadRequest(new { message = "Enter your name, organization, valid email, and a password of 12–128 characters." });
    var email = request.Email.Trim().ToLowerInvariant();
    var normalizedEmail = email.ToUpperInvariant();
    if (await db.AxiHireUserCredentials.AnyAsync(x => x.NormalizedEmail == normalizedEmail && x.Role == "Employer", ct))
        return Results.Conflict(new { message = "Unable to create an account with this email. Try signing in." });
    var organization = new RecruiterOrganization { Name = request.OrganizationName.Trim(), ContactEmail = email, IsVerified = false };
    var credential = new AxiHireUserCredential
    {
        Email = email, NormalizedEmail = normalizedEmail, DisplayName = request.FullName.Trim(), Role = "Employer",
        UserName = "recruiter." + Guid.NewGuid().ToString("N"), RecruiterOrganization = organization, IsActive = true
    };
    credential.NormalizedUserName = credential.UserName.ToUpperInvariant();
    AxiHireCredentialHasher.SetPassword(credential, request.Password);
    db.AxiHireUserCredentials.Add(credential);
    try { await db.SaveChangesAsync(ct); }
    catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: "23505" })
    { return Results.Conflict(new { message = "Unable to create an account with this email. Try signing in." }); }
    return Results.Ok(new { message = "Recruiter account created. Sign in using your email and password." });
}).AllowAnonymous();

app.MapPost("/api/auth/reset-password", async (
    AxiHireResetPasswordRequestDto request,
    AxiHireDbContext hireContext,
    SharedStudentLogin studentLogin,
    IConfiguration configuration,
    CancellationToken cancellationToken) =>
{
    if (string.Equals(request.Role?.Trim(), "Student", StringComparison.OrdinalIgnoreCase))
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12 ||
            Encoding.UTF8.GetByteCount(request.NewPassword) > 72 || request.NewPassword == request.CurrentPassword)
            return Results.BadRequest(new { message = "Use a different password with at least 12 characters and at most 72 UTF-8 bytes." });
        var student = await studentLogin.ChangePasswordAsync(request.LoginId, request.CurrentPassword, request.NewPassword, cancellationToken);
        return student is null ? Results.Unauthorized() : Results.Ok(ToLoginDto(student, configuration));
    }
    if (request.Role is not ("Employer" or "Admin")) return Results.Unauthorized();
    var credential = await FindCredentialAsync(hireContext, request.LoginId, request.Role, cancellationToken);

    if (credential == null ||
        !credential.IsActive ||
        !AxiHireCredentialHasher.VerifyPassword(
            request.CurrentPassword,
            credential.PasswordHash,
            credential.PasswordSalt))
    {
        return Results.Unauthorized();
    }

    if (string.IsNullOrWhiteSpace(request.NewPassword) ||
        request.NewPassword.Length < 8 ||
        request.NewPassword.Equals(request.CurrentPassword, StringComparison.Ordinal))
    {
        return Results.BadRequest(new
        {
            message = "New password must be at least 8 characters and different from the current password."
        });
    }

    AxiHireCredentialHasher.SetPassword(credential, request.NewPassword);
    credential.MustChangePassword = false;
    credential.LastLoginAt = DateTime.UtcNow;
    await hireContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(ToLoginDto(credential, configuration));
}).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
app.MapGet("/api/demo-logins", async (
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
    var credentialLogins = await hireContext.AxiHireUserCredentials
        .AsNoTracking()
        .Where(x => x.IsActive)
        .OrderBy(x => x.DisplayName)
        .Select(x => new AxiHireLoginDto
        {
            Role = x.Role,
            UserName = x.UserName,
            Email = x.Email,
            DisplayName = x.DisplayName,
            CandidateId = x.CandidatePassportSnapshotId,
            OrganizationId = x.RecruiterOrganizationId,
            MustChangePassword = x.MustChangePassword
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(credentialLogins);
}).AllowAnonymous();
}

app.MapGet("/api/candidates", async (
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var organizationId = RequiredClaimGuid(user, "organization_id");
    return Results.Ok(await candidateService.GetCandidatesAsync(organizationId, cancellationToken));
}).RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapGet("/api/candidates/{candidateId:guid}", async (
    Guid candidateId,
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    Guid? organizationId = null;
    if (user.IsInRole("Employer")) organizationId = RequiredClaimGuid(user, "organization_id");
    else if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    var candidate = await candidateService.GetCandidateAsync(candidateId, organizationId, cancellationToken);
    return candidate == null ? Results.NotFound() : Results.Ok(candidate);
}).RequireAuthorization(policy => policy.RequireRole("Employer", "Student"));

app.MapGet("/api/passport/{axiCoreUserId:guid}", async (
    Guid axiCoreUserId,
    IAxiPassportService passportService,
    CancellationToken cancellationToken) =>
{
    var passport = await passportService.GetByAxiCoreUserIdAsync(axiCoreUserId, cancellationToken);
    return passport == null ? Results.NotFound() : Results.Ok(passport);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapPost("/api/passport/{axiCoreUserId:guid}", async (
    Guid axiCoreUserId,
    SaveAxiPassportProfileRequestDto request,
    IAxiPassportService passportService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await passportService.SaveAsync(axiCoreUserId, request, cancellationToken));
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapGet("/api/passport/candidates/{candidateId:guid}/analytics", async (
    Guid candidateId,
    bool refresh,
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    IAxiPassportAnalyticsService analyticsService,
    CancellationToken cancellationToken) =>
{
    Guid? organizationId = null;
    if (user.IsInRole("Employer")) organizationId = RequiredClaimGuid(user, "organization_id");
    else if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    if (await candidateService.GetCandidateAsync(candidateId, organizationId, cancellationToken) is null) return Results.NotFound();

    var analytics = await analyticsService.GetByCandidateIdAsync(candidateId, refresh, cancellationToken);
    return analytics == null ? Results.NotFound() : Results.Ok(analytics);
}).RequireAuthorization(policy => policy.RequireRole("Employer", "Student"));

app.MapGet("/api/passport/users/{axiCoreUserId:guid}/analytics", async (
    Guid axiCoreUserId,
    bool refresh,
    IAxiPassportAnalyticsService analyticsService,
    CancellationToken cancellationToken) =>
{
    var analytics = await analyticsService.GetByAxiCoreUserIdAsync(
        axiCoreUserId,
        refresh,
        cancellationToken);

    return analytics == null ? Results.NotFound() : Results.Ok(analytics);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapGet("/api/jobs", async (
    ClaimsPrincipal user,
    string? search,
    string? role,
    string? location,
    string? workMode,
    string? experience,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
    Guid? candidateId = user.Identity?.IsAuthenticated == true && user.IsInRole("Student") ? RequiredClaimGuid(user, "candidate_id") : null;
    var jobs = await hireContext.JobPostings
        .AsNoTracking()
        .Include(x => x.RecruiterOrganization)
        .Where(x => x.Status == "Open")
        .OrderByDescending(x => x.PostedAt)
        .ToListAsync(cancellationToken);

    if (!string.IsNullOrWhiteSpace(search))
    {
        jobs = jobs
            .Where(x =>
                Contains(x.Title, search) ||
                Contains(x.Description, search) ||
                Contains(x.RequiredSkills, search) ||
                Contains(x.TechnologyStack, search))
            .ToList();
    }

    if (!string.IsNullOrWhiteSpace(role))
    {
        jobs = jobs.Where(x => Contains(x.RoleCategory, role) || Contains(x.Title, role)).ToList();
    }

    if (!string.IsNullOrWhiteSpace(location))
    {
        jobs = jobs.Where(x => Contains(x.Location, location) || Contains(x.WorkMode, location)).ToList();
    }

    if (!string.IsNullOrWhiteSpace(workMode))
    {
        jobs = jobs.Where(x => Contains(x.WorkMode, workMode)).ToList();
    }

    if (!string.IsNullOrWhiteSpace(experience))
    {
        jobs = jobs.Where(x => Contains(x.ExperienceLevel, experience)).ToList();
    }

    var candidate = candidateId.HasValue
        ? await hireContext.CandidatePassportSnapshots
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == candidateId.Value, cancellationToken)
        : null;

    var jobIds = jobs.Select(x => x.Id).ToArray();
    var applicationCounts = await hireContext.JobApplications
        .AsNoTracking()
        .Where(x => jobIds.Contains(x.JobPostingId))
        .GroupBy(x => x.JobPostingId)
        .Select(x => new { JobId = x.Key, Count = x.Count() })
        .ToListAsync(cancellationToken);

    var hiredCounts = await hireContext.JobApplications
        .AsNoTracking()
        .Where(x => jobIds.Contains(x.JobPostingId) && x.Status == "Hired")
        .GroupBy(x => x.JobPostingId)
        .Select(x => new { JobId = x.Key, Count = x.Count() })
        .ToListAsync(cancellationToken);

    var appliedJobIds = candidateId.HasValue
        ? await hireContext.JobApplications
            .AsNoTracking()
            .Where(x => x.CandidatePassportSnapshotId == candidateId.Value && jobIds.Contains(x.JobPostingId))
            .Select(x => x.JobPostingId)
            .ToListAsync(cancellationToken)
        : new List<Guid>();

    return Results.Ok(jobs.Select(job => ToJobDto(
        job,
        candidate,
        applicationCounts.FirstOrDefault(x => x.JobId == job.Id)?.Count ?? 0,
        hiredCounts.FirstOrDefault(x => x.JobId == job.Id)?.Count ?? 0,
        appliedJobIds.Contains(job.Id))).ToList());
}).AllowAnonymous();

app.MapGet("/api/employer/jobs", async (
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    Results.Ok(await workflowService.GetEmployerJobsAsync(
        RequiredClaimGuid(user, "organization_id"),
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPost("/api/jobs", async (
    CreateJobPostingRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.CreateJobAsync(
        RequiredClaimGuid(user, "organization_id"), request, cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPut("/api/jobs/{jobId:guid}/close", async (
    Guid jobId,
    CloseJobPostingRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.CloseJobAsync(
        RequiredClaimGuid(user, "organization_id"), jobId, request, cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPost("/api/jobs/{jobId:guid}/applications", async (
    Guid jobId,
    ApplyJobRequestDto request,
    ClaimsPrincipal user,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
    var job = await hireContext.JobPostings
        .Include(x => x.RecruiterOrganization)
        .FirstOrDefaultAsync(x => x.Id == jobId && x.Status == "Open", cancellationToken);

    var candidateId = RequiredClaimGuid(user, "candidate_id");
    var candidate = await hireContext.CandidatePassportSnapshots
        .FirstOrDefaultAsync(x => x.Id == candidateId, cancellationToken);

    if (job == null || candidate == null)
    {
        return Results.NotFound();
    }

    var application = await hireContext.JobApplications
        .Include(x => x.JobPosting)
        .ThenInclude(x => x.RecruiterOrganization)
        .Include(x => x.CandidatePassportSnapshot)
        .FirstOrDefaultAsync(
            x => x.JobPostingId == jobId && x.CandidatePassportSnapshotId == candidate.Id,
            cancellationToken);

    if (application == null)
    {
        application = new JobApplication
        {
            JobPosting = job,
            CandidatePassportSnapshot = candidate,
            Status = "Applied",
            MatchScore = CalculateJobMatch(job, candidate),
            AppliedAt = DateTime.UtcNow
        };
        application.StatusHistory.Add(new JobApplicationStatusHistory
        {
            JobApplicationId = application.Id,
            JobApplication = application,
            FromStatus = string.Empty,
            ToStatus = "Applied",
            ChangedByRole = "Student",
            ChangedByName = candidate.DisplayName,
            Feedback = "Application submitted.",
            CreatedAt = DateTime.UtcNow
        });
        hireContext.JobApplications.Add(application);
    }

    application.CoverNote = string.IsNullOrWhiteSpace(request.CoverNote)
        ? $"I am interested in {job.Title}."
        : request.CoverNote.Trim();
    application.UpdatedAt = DateTime.UtcNow;

    hireContext.CandidateAccessAuditEntries.Add(new CandidateAccessAuditEntry
    {
        CandidatePassportSnapshotId = candidate.Id,
        RecruiterName = "Student",
        RecruiterEmail = candidate.EmailAddress,
        OrganizationName = job.RecruiterOrganization.Name,
        Action = "JobApplied",
        Summary = $"Applied for {job.Title}",
        CreatedAt = DateTime.UtcNow
    });

    await hireContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(ToApplicationDto(application));
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/applications", async (
    Guid? candidateId,
    Guid? organizationId,
    Guid? jobId,
    string? status,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
{
    candidateId = user.IsInRole("Student") ? RequiredClaimGuid(user, "candidate_id") : null;
    organizationId = user.IsInRole("Employer") ? RequiredClaimGuid(user, "organization_id") : null;
    return Results.Ok(await workflowService.GetApplicationsAsync(
        organizationId, candidateId, jobId, status, cancellationToken));
}).RequireAuthorization(policy => policy.RequireRole("Employer", "Student"));

app.MapPut("/api/applications/{applicationId:guid}/status", async (
    Guid applicationId,
    UpdateApplicationStatusRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.UpdateApplicationStatusAsync(
        RequiredClaimGuid(user, "organization_id"),
        applicationId,
        user.Identity?.Name ?? "Employer",
        request,
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPut("/api/applications/{applicationId:guid}/interview", async (
    Guid applicationId,
    ScheduleInterviewRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.ScheduleInterviewAsync(
        RequiredClaimGuid(user, "organization_id"),
        applicationId,
        user.Identity?.Name ?? "Employer",
        request,
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPut("/api/applications/{applicationId:guid}/interview/status", async (
    Guid applicationId,
    UpdateInterviewStatusRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.UpdateInterviewAsync(
        applicationId,
        user.IsInRole("Employer") ? RequiredClaimGuid(user, "organization_id") : null,
        user.IsInRole("Student") ? RequiredClaimGuid(user, "candidate_id") : null,
        user.IsInRole("Employer") ? "Employer" : "Student",
        user.Identity?.Name ?? "AxiHire user",
        request,
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer", "Student"));

app.MapPost("/api/applications/{applicationId:guid}/offer", async (
    Guid applicationId,
    ReleaseOfferRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.ReleaseOfferAsync(
        RequiredClaimGuid(user, "organization_id"),
        applicationId,
        user.Identity?.Name ?? "Employer",
        request,
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPut("/api/applications/{applicationId:guid}/offer/status", async (
    Guid applicationId,
    UpdateOfferStatusRequestDto request,
    ClaimsPrincipal user,
    IHiringWorkflowService workflowService,
    CancellationToken cancellationToken) =>
    ToWorkflowHttpResult(await workflowService.RespondToOfferAsync(
        RequiredClaimGuid(user, "candidate_id"),
        applicationId,
        user.Identity?.Name ?? "Student",
        request,
        cancellationToken)))
    .RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapPost("/api/candidates/{candidateId:guid}/invites", async (
    Guid candidateId,
    CreateCandidateInviteRequestDto request,
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var organizationId = RequiredClaimGuid(user, "organization_id");
    request.ContactEmail = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
    var invite = await candidateService.CreateInviteAsync(candidateId, organizationId, request, cancellationToken);
    return invite == null ? Results.NotFound() : Results.Ok(invite);
}).RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPost("/api/candidates/{candidateId:guid}/notes", async (
    Guid candidateId,
    SaveCandidateNoteRequestDto request,
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.NoteText))
    {
        return Results.BadRequest(new { message = "Note text is required." });
    }

    var organizationId = RequiredClaimGuid(user, "organization_id");
    request.RecruiterName = user.Identity?.Name ?? "Recruiter";
    request.RecruiterEmail = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
    var note = await candidateService.AddNoteAsync(candidateId, organizationId, request, cancellationToken);
    return note == null ? Results.NotFound() : Results.Ok(note);
}).RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPost("/api/candidates/{candidateId:guid}/shortlist", async (
    Guid candidateId,
    ShortlistCandidateRequestDto request,
    ClaimsPrincipal user,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var organizationId = RequiredClaimGuid(user, "organization_id");
    request.RecruiterName = user.Identity?.Name ?? "Recruiter";
    request.RecruiterEmail = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
    var updated = await candidateService.SetShortlistAsync(candidateId, organizationId, request, cancellationToken);
    return updated ? Results.NoContent() : Results.NotFound();
}).RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapGet("/api/recruiter-organizations", async (AxiHireDbContext context, CancellationToken ct) =>
    Results.Ok(await context.RecruiterOrganizations.AsNoTracking().Where(x => x.IsVerified).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct)))
    .RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/candidates/{candidateId:guid}/consent", async (Guid candidateId, ClaimsPrincipal user, AxiHireDbContext context, CancellationToken ct) =>
{
    if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    var value = await context.CandidatePassportSnapshots.AsNoTracking().Where(x => x.Id == candidateId)
        .Select(x => new UpdateCandidateConsentRequestDto { PrivacyConsent = x.PrivacyConsent, DataProcessingConsent = x.DataProcessingConsent, EmployerProfileSharingConsent = x.EmployerProfileSharingConsent }).SingleOrDefaultAsync(ct);
    return value is null ? Results.NotFound() : Results.Ok(value);
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapPut("/api/candidates/{candidateId:guid}/consent", async (Guid candidateId, UpdateCandidateConsentRequestDto request, ClaimsPrincipal user, AxiHireDbContext context, CancellationToken ct) =>
{
    if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    var candidate = await context.CandidatePassportSnapshots.SingleOrDefaultAsync(x => x.Id == candidateId, ct);
    if (candidate is null) return Results.NotFound();
    candidate.PrivacyConsent = request.PrivacyConsent;
    candidate.DataProcessingConsent = request.DataProcessingConsent;
    candidate.EmployerProfileSharingConsent = request.EmployerProfileSharingConsent;
    if (!request.EmployerProfileSharingConsent)
    {
        var now = DateTime.UtcNow;
        foreach (var grant in await context.CandidateSharingGrants.Where(x => x.CandidatePassportSnapshotId == candidateId && x.IsActive).ToListAsync(ct)) { grant.IsActive = false; grant.RevokedAt = now; }
        foreach (var invite in await context.CandidateVerificationInvites.Where(x => x.CandidatePassportSnapshotId == candidateId && x.Status != "Revoked").ToListAsync(ct)) invite.Status = "Revoked";
    }
    await context.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/candidates/{candidateId:guid}/sharing", async (Guid candidateId, ClaimsPrincipal user, AxiHireDbContext context, CancellationToken ct) =>
{
    if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    var organizations = await context.RecruiterOrganizations.AsNoTracking().Where(x => x.IsVerified).OrderBy(x => x.Name).ToListAsync(ct);
    var grants = await context.CandidateSharingGrants.AsNoTracking().Where(x => x.CandidatePassportSnapshotId == candidateId).ToListAsync(ct);
    return Results.Ok(organizations.Select(o => { var g = grants.SingleOrDefault(x => x.RecruiterOrganizationId == o.Id); return new CandidateSharingDto { OrganizationId = o.Id, OrganizationName = o.Name, IsActive = g?.IsActive ?? true, GrantedAt = g?.GrantedAt ?? DateTime.MinValue, ExpiresAt = g?.ExpiresAt, RevokedAt = g?.RevokedAt, Scope = g?.Scope ?? "RecruiterProfile" }; }));
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapPut("/api/candidates/{candidateId:guid}/sharing/{organizationId:guid}", async (Guid candidateId, Guid organizationId, UpdateCandidateSharingRequestDto request, ClaimsPrincipal user, AxiHireDbContext context, CancellationToken ct) =>
{
    if (RequiredClaimGuid(user, "candidate_id") != candidateId) return Results.Forbid();
    if (!await context.RecruiterOrganizations.AnyAsync(x => x.Id == organizationId && x.IsVerified, ct)) return Results.NotFound();
    var grant = await context.CandidateSharingGrants.SingleOrDefaultAsync(x => x.CandidatePassportSnapshotId == candidateId && x.RecruiterOrganizationId == organizationId, ct);
    if (grant is null) { grant = new CandidateSharingGrant { CandidatePassportSnapshotId = candidateId, RecruiterOrganizationId = organizationId }; context.CandidateSharingGrants.Add(grant); }
    grant.IsActive = request.IsActive; grant.Scope = string.IsNullOrWhiteSpace(request.Scope) ? "RecruiterProfile" : request.Scope.Trim(); grant.ExpiresAt = request.ExpiresAt; grant.ChangedByCredentialId = RequiredClaimGuid(user, ClaimTypes.NameIdentifier);
    if (request.IsActive) { grant.GrantedAt = DateTime.UtcNow; grant.RevokedAt = null; } else { grant.RevokedAt = DateTime.UtcNow; foreach (var invite in await context.CandidateVerificationInvites.Where(x => x.CandidatePassportSnapshotId == candidateId && x.RecruiterOrganizationId == organizationId && x.Status != "Revoked").ToListAsync(ct)) invite.Status = "Revoked"; }
    await context.SaveChangesAsync(ct); return Results.Ok(new CandidateSharingDto { OrganizationId = organizationId, IsActive = grant.IsActive, GrantedAt = grant.GrantedAt, ExpiresAt = grant.ExpiresAt, RevokedAt = grant.RevokedAt, Scope = grant.Scope });
}).RequireAuthorization(policy => policy.RequireRole("Student"));
app.MapGet("/api/verify/{verificationCode}", async (
    string verificationCode,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var candidate = await candidateService.VerifyCandidateAccessAsync(verificationCode, cancellationToken);
    return candidate == null ? Results.NotFound() : Results.Ok(candidate);
}).AllowAnonymous();

app.MapPost("/api/internal/integration-events", async (
    QueueIntegrationEventRequestDto request,
    HttpRequest httpRequest,
    IConfiguration configuration,
    IIntegrationEventService eventService,
    CancellationToken cancellationToken) =>
{
    var configuredKey = configuration["IntegrationEvents:ApiKey"];
    if (string.IsNullOrWhiteSpace(configuredKey) ||
        !string.Equals(httpRequest.Headers["X-AxiCore-Event-Key"], configuredKey, StringComparison.Ordinal))
    {
        return Results.Unauthorized();
    }

    var eventId = await eventService.EnqueueAsync(request, cancellationToken);
    return Results.Accepted($"/api/internal/integration-events/{eventId}", new { eventId });
}).AllowAnonymous();

app.MapGet("/api/internal/integration-events", async (
    int take,
    IIntegrationEventService eventService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await eventService.GetRecentAsync(take == 0 ? 25 : take, cancellationToken));
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapPost("/api/passport/users/{axiCoreUserId:guid}/synchronize", async (
    Guid axiCoreUserId,
    IIntegrationEventService eventService,
    CancellationToken cancellationToken) =>
{
    var eventId = await eventService.EnqueuePassportRefreshAsync(
        axiCoreUserId,
        "ManualSynchronizationRequested",
        cancellationToken);
    return Results.Accepted($"/api/internal/integration-events/{eventId}", new { eventId });
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapGet("/api/passport/users/{axiCoreUserId:guid}/recommendations", async (
    Guid axiCoreUserId,
    bool refresh,
    IAiRecommendationService recommendationService,
    CancellationToken cancellationToken) =>
{
    var recommendation = await recommendationService.GetAsync(axiCoreUserId, refresh, cancellationToken);
    return recommendation == null ? Results.NotFound() : Results.Ok(recommendation);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapPost("/api/passport/candidates/{candidateId:guid}/evidence", async (
    Guid candidateId, SaveTalentEvidenceRequestDto request, ITalentPassportService service, CancellationToken cancellationToken) =>
{
    try
    {
        var evidence = await service.AddEvidenceAsync(candidateId, request, cancellationToken);
        return evidence is null ? Results.NotFound() : Results.Created($"/api/passport/candidates/{candidateId}/evidence/{evidence.Id}", evidence);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapDelete("/api/passport/candidates/{candidateId:guid}/evidence/{evidenceId:guid}", async (
    Guid candidateId, Guid evidenceId, ITalentPassportService service, CancellationToken cancellationToken) =>
    await service.DeleteEvidenceAsync(candidateId, evidenceId, cancellationToken) ? Results.NoContent() : Results.NotFound())
    .RequireAuthorization(policy => policy.RequireRole("Admin"));

app.MapPost("/api/jobs/{jobId:guid}/fit", async (
    Guid jobId, RoleFitRequestDto request, ClaimsPrincipal user, AxiHireDbContext context, ICandidateVerificationService candidateService, ITalentPassportService service, CancellationToken cancellationToken) =>
{
    var organizationId = RequiredClaimGuid(user, "organization_id");
    if (!await context.JobPostings.AnyAsync(x => x.Id == jobId && x.RecruiterOrganizationId == organizationId, cancellationToken) ||
        await candidateService.GetCandidateAsync(request.CandidateId, organizationId, cancellationToken) is null) return Results.NotFound();
    var fit = await service.CalculateRoleFitAsync(jobId, request, cancellationToken);
    return fit is null ? Results.NotFound() : Results.Ok(fit);
}).RequireAuthorization(policy => policy.RequireRole("Employer"));

app.MapPost("/api/jobs/{jobId:guid}/compare", async (
    Guid jobId, CandidateComparisonRequestDto request, ClaimsPrincipal user,
    AxiHireDbContext context, ICandidateVerificationService candidateService,
    ITalentPassportService service, CancellationToken cancellationToken) =>
{
    var organizationId = RequiredClaimGuid(user, "organization_id");
    if (!await context.JobPostings.AnyAsync(
        x => x.Id == jobId && x.RecruiterOrganizationId == organizationId, cancellationToken))
        return Results.NotFound();

    if (request.CandidateIds is null || request.CandidateIds.Count == 0 || request.CandidateIds.Count > 50)
        return Results.BadRequest(new { message = "Select between 1 and 50 candidates." });

    // Check every candidate before scoring any of them; never return a partially authorized comparison.
    foreach (var candidateId in request.CandidateIds.Distinct())
    {
        if (await candidateService.GetCandidateAsync(candidateId, organizationId, cancellationToken) is null)
            return Results.NotFound();
    }

    return Results.Ok(await service.CompareCandidatesAsync(jobId, request, cancellationToken));
}).RequireAuthorization(policy => policy.RequireRole("Employer"));
app.Run();

/// <summary>
/// Resolves data protection keys path for the current component.
/// </summary>
static string ResolveDataProtectionKeysPath(
    WebApplicationBuilder builder,
    string applicationName)
{
    var configuredPath = builder.Configuration["DataProtection:KeysPath"];
    if (!string.IsNullOrWhiteSpace(configuredPath))
    {
        return configuredPath;
    }

    var homePath = Environment.GetEnvironmentVariable("HOME");
    return !string.IsNullOrWhiteSpace(homePath)
        ? Path.Combine(homePath, ".aspnet", "DataProtection-Keys", applicationName)
        : Path.Combine(builder.Environment.ContentRootPath, "DataProtectionKeys");
}

/// <summary>
/// Retrieves allowed origins for the current component.
/// </summary>
static string[] GetAllowedOrigins(
    IConfiguration configuration,
    params string[] defaults)
{
    var configuredOrigins = configuration
        .GetSection("Cors:AllowedOrigins")
        .GetChildren()
        .Select(x => x.Value)
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Select(x => x!)
        .ToArray();

    if (configuredOrigins.Length > 0)
    {
        return configuredOrigins;
    }

    var commaSeparatedOrigins = configuration["Cors:AllowedOrigins"];
    return !string.IsNullOrWhiteSpace(commaSeparatedOrigins)
        ? commaSeparatedOrigins
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        : defaults;
}

/// <summary>
/// Finds credential for the current component.
/// </summary>
static async Task<AxiHireUserCredential?> FindCredentialAsync(
    AxiHireDbContext hireContext,
    string loginId,
    string role,
    CancellationToken cancellationToken)
{
    if (string.IsNullOrWhiteSpace(loginId))
    {
        return null;
    }

    var normalizedLogin = NormalizeLogin(loginId);
    var normalizedRole = role.Trim();

    return await hireContext.AxiHireUserCredentials
        .FirstOrDefaultAsync(
            x => (string.IsNullOrWhiteSpace(normalizedRole) || x.Role == normalizedRole) &&
                (x.NormalizedUserName == normalizedLogin || x.NormalizedEmail == normalizedLogin),
            cancellationToken);
}

/// <summary>
/// Performs the to login dto operation for the current component.
/// </summary>
static AxiHireLoginDto ToLoginDto(AxiHireUserCredential credential, IConfiguration configuration) => new()
{
    Token = CreateToken(credential, configuration),
    Role = credential.Role,
    UserName = credential.UserName,
    Email = credential.Email,
    DisplayName = credential.DisplayName,
    CandidateId = credential.CandidatePassportSnapshotId,
    OrganizationId = credential.RecruiterOrganizationId,
    MustChangePassword = credential.MustChangePassword
};

/// <summary>
/// Creates token for the current component.
/// </summary>
static string CreateToken(AxiHireUserCredential credential, IConfiguration configuration)
{
    var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, credential.Id.ToString()), new(ClaimTypes.Name, credential.DisplayName), new(ClaimTypes.Email, credential.Email), new(ClaimTypes.Role, credential.Role) };
    if (credential.CandidatePassportSnapshotId.HasValue) claims.Add(new Claim("candidate_id", credential.CandidatePassportSnapshotId.Value.ToString()));
    if (credential.RecruiterOrganizationId.HasValue) claims.Add(new Claim("organization_id", credential.RecruiterOrganizationId.Value.ToString()));
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
    var token = new JwtSecurityToken(configuration["Jwt:Issuer"], configuration["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddMinutes(configuration.GetValue<double>("Jwt:DurationInMinutes", 480)), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
    return new JwtSecurityTokenHandler().WriteToken(token);
}
/// <summary>
/// Performs the required claim guid operation for the current component.
/// </summary>
static Guid RequiredClaimGuid(ClaimsPrincipal user, string claimType)
{
    var value = user.FindFirstValue(claimType);
    if (!Guid.TryParse(value, out var id)) throw new UnauthorizedAccessException($"Required claim '{claimType}' is missing.");
    return id;
}
/// <summary>
/// Normalizes login for the current component.
/// </summary>
static string NormalizeLogin(string value) =>
    value.Trim().ToUpperInvariant();

/// <summary>
/// Performs the to job dto operation for the current component.
/// </summary>
static JobPostingDto ToJobDto(
    JobPosting job,
    CandidatePassportSnapshot? candidate,
    int applicationCount,
    int filledVacancies,
    bool hasApplied)
{
    return new JobPostingDto
    {
        Id = job.Id,
        OrganizationId = job.RecruiterOrganizationId,
        OrganizationName = job.RecruiterOrganization.Name,
        Title = job.Title,
        RoleCategory = job.RoleCategory,
        Description = job.Description,
        RequiredSkills = job.RequiredSkills,
        TechnologyStack = job.TechnologyStack,
        Location = job.Location,
        WorkMode = job.WorkMode,
        EmploymentType = job.EmploymentType,
        ExperienceLevel = job.ExperienceLevel,
        SalaryRange = job.SalaryRange,
        MinimumReadinessScore = job.MinimumReadinessScore,
        VacancyCount = job.VacancyCount,
        FilledVacancies = filledVacancies,
        Status = job.Status,
        PostedAt = job.PostedAt,
        ClosesAt = job.ClosesAt,
        ClosedAt = job.ClosedAt,
        CloseReasonCode = job.CloseReasonCode,
        CloseReasonText = job.CloseReasonText,
        ApplicationCount = applicationCount,
        HasApplied = hasApplied,
        MatchScore = candidate == null ? 0 : CalculateJobMatch(job, candidate)
    };
}

/// <summary>
/// Performs the to application dto operation for the current component.
/// </summary>
static JobApplicationDto ToApplicationDto(JobApplication application)
{
    return new JobApplicationDto
    {
        Id = application.Id,
        JobId = application.JobPostingId,
        JobTitle = application.JobPosting.Title,
        OrganizationName = application.JobPosting.RecruiterOrganization.Name,
        CandidateId = application.CandidatePassportSnapshotId,
        CandidateName = application.CandidatePassportSnapshot.DisplayName,
        CandidateEmail = application.CandidatePassportSnapshot.EmailAddress,
        CandidatePrimarySkill = application.CandidatePassportSnapshot.PrimarySkill,
        CandidateReadinessScore = application.CandidatePassportSnapshot.ReadinessScore,
        CandidateEmploymentStatus = application.CandidatePassportSnapshot.EmploymentStatus,
        Status = application.Status,
        MatchScore = application.MatchScore,
        CoverNote = application.CoverNote,
        AppliedAt = application.AppliedAt,
        UpdatedAt = application.UpdatedAt
    };
}

/// <summary>
/// Converts a service workflow result into a consistent HTTP response.
/// </summary>
static IResult ToWorkflowHttpResult<T>(HiringWorkflowResult<T> result)
{
    if (result.Succeeded)
    {
        return Results.Ok(result.Value);
    }

    var problem = new { error = result.ErrorCode, message = result.Message };
    return result.ErrorCode switch
    {
        "NotFound" => Results.NotFound(problem),
        "Conflict" => Results.Conflict(problem),
        "Forbidden" => Results.Json(problem, statusCode: StatusCodes.Status403Forbidden),
        _ => Results.BadRequest(problem)
    };
}

/// <summary>
/// Calculates job match for the current component.
/// </summary>
static int CalculateJobMatch(JobPosting job, CandidatePassportSnapshot candidate)
{
    var score = 0;
    score += candidate.ReadinessScore >= job.MinimumReadinessScore ? 25 : 10;
    score += OverlapScore(job.RequiredSkills, $"{candidate.ProgrammingLanguages}, {candidate.Frameworks}, {candidate.Tools}", 35);
    score += OverlapScore(job.TechnologyStack, candidate.PreferredTechnologyStack, 20);
    score += Contains(candidate.PreferredLocation, job.Location) ||
        Contains(candidate.WorkPreference, job.WorkMode) ||
        candidate.WillingToRelocate ? 10 : 0;
    score += Contains(candidate.DesiredJobRole, job.Title) ||
        Contains(candidate.DesiredJobRole, job.RoleCategory) ? 10 : 0;
    return Math.Clamp(score, 0, 100);
}

/// <summary>
/// Performs the overlap score operation for the current component.
/// </summary>
static int OverlapScore(string required, string actual, int maxScore)
{
    var requiredTokens = Tokens(required);
    if (requiredTokens.Count == 0 || string.IsNullOrWhiteSpace(actual))
    {
        return 0;
    }

    var matches = requiredTokens.Count(token => Contains(actual, token));
    return Math.Clamp((int)Math.Round(maxScore * (matches / (decimal)requiredTokens.Count)), 0, maxScore);
}

/// <summary>
/// Performs the tokens operation for the current component.
/// </summary>
static List<string> Tokens(string value)
{
    return string.IsNullOrWhiteSpace(value)
        ? new List<string>()
        : value.Split(
                new[] { ',', ';', '/', '|', '\n', '\r' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length > 1)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}

/// <summary>
/// Performs the contains operation for the current component.
/// </summary>
static bool Contains(string value, string? search)
{
    return !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(search) &&
        value.Contains(search, StringComparison.OrdinalIgnoreCase);
}
