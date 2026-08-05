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
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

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
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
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
                "http://localhost:5267",
                "https://localhost:7267",
                "http://localhost:5067"));
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var coreContext = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
    var hireContext = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();

    await coreContext.Database.EnsureCreatedAsync();
    await hireContext.Database.EnsureCreatedAsync();

    if (coreContext.Database.IsNpgsql())
    {
        await coreContext.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "EmailConfirmed" boolean NOT NULL DEFAULT false;
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "MustResetPassword" boolean NOT NULL DEFAULT false;
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LastLoginAt" timestamp with time zone NULL;
            """);
    }

    await AxiHireSchemaGuard.EnsureAsync(hireContext);

    if (hireContext.Database.IsNpgsql())
    {
        await hireContext.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "VerificationCode" character varying(80) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessToken" character varying(160) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "VerificationUrl" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessedAt" timestamp with time zone NULL;
            ALTER TABLE "CandidateVerificationInvites" ADD COLUMN IF NOT EXISTS "AccessedByEmail" character varying(240) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ProfilePhotoUrl" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DateOfBirth" timestamp with time zone NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Gender" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Nationality" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MobileNumber" character varying(60) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmailAddress" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentAddress" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PermanentAddress" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredLanguage" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GovernmentIdType" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GovernmentIdReference" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "StudentIdNumber" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CollegeIdNumber" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "HighestQualification" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentQualification" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "SchoolName" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "HigherSecondarySchool" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Diploma" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CollegeOrUniversity" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Degree" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "BranchOrSpecialization" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "YearOfAdmission" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ExpectedGraduationYear" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GraduationYear" integer NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CgpaOrPercentage" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Backlogs" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentStatus" character varying(120) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentCompany" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreviousCompanies" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "JobTitle" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "YearsOfExperience" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmploymentType" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Industry" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CurrentSalary" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ExpectedSalary" numeric NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "NoticePeriod" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkLocation" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkMode" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DesiredJobRole" character varying(160) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredTechnologyStack" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredIndustry" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredLocation" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WorkPreference" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "WillingToRelocate" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredCompanySize" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ProgrammingLanguages" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Frameworks" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Databases" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CloudPlatforms" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Tools" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "Certifications" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreviousProjects" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "GitHubProfile" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PortfolioWebsite" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "LinkedInProfile" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "StackOverflowProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "KaggleProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "BehanceOrDribbbleProfile" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "ResumeUploaded" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PortfolioAvailable" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MockInterviewCompleted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "InternshipCompleted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PreferredJoiningDate" timestamp with time zone NULL;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactName" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactRelationship" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactPhone" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmergencyContactEmail" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "TermsAccepted" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PrivacyConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DataProcessingConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EducationVerificationConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmploymentVerificationConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "EmployerProfileSharingConsent" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "CommunicationPreferences" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "MarketingPreferences" boolean NOT NULL DEFAULT false;
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DataSharingPreferences" text NOT NULL DEFAULT '';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "PersonalIdentityStatus" text NOT NULL DEFAULT 'Self-Declared';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "VerifiedIdentityStatus" text NOT NULL DEFAULT 'Self-Declared';
            ALTER TABLE "CandidatePassportSnapshots" ADD COLUMN IF NOT EXISTS "DynamicProfessionalStatus" text NOT NULL DEFAULT 'Platform Generated';
            CREATE TABLE IF NOT EXISTS "CandidateShortlistEntries" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "IsActive" boolean NOT NULL,
                "ShortlistedAt" timestamp with time zone NOT NULL,
                "RemovedAt" timestamp with time zone NULL,
                CONSTRAINT "PK_CandidateShortlistEntries" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateShortlistEntries_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "CandidateRecruiterNotes" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "NoteText" character varying(2000) NOT NULL,
                "Visibility" character varying(80) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_CandidateRecruiterNotes" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateRecruiterNotes_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "CandidateAccessAuditEntries" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "RecruiterName" character varying(160) NOT NULL,
                "RecruiterEmail" character varying(240) NOT NULL,
                "OrganizationName" character varying(180) NOT NULL,
                "Action" character varying(80) NOT NULL,
                "Summary" character varying(500) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_CandidateAccessAuditEntries" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_CandidateAccessAuditEntries_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiPassportDocuments" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "DocumentType" character varying(120) NOT NULL,
                "FileName" character varying(240) NOT NULL,
                "FileUrl" character varying(1000) NOT NULL,
                "VerificationStatus" character varying(80) NOT NULL,
                "UploadedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_AxiPassportDocuments" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiPassportDocuments_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE TABLE IF NOT EXISTS "AxiPassportVerificationItems" (
                "Id" uuid NOT NULL,
                "CandidatePassportSnapshotId" uuid NOT NULL,
                "InformationName" character varying(160) NOT NULL,
                "VerificationStatus" character varying(80) NOT NULL,
                "VerificationSource" character varying(160) NOT NULL,
                "VerifiedBy" character varying(160) NOT NULL,
                "VerifiedAt" timestamp with time zone NULL,
                "VerificationMethod" character varying(160) NOT NULL,
                "Notes" character varying(1000) NOT NULL,
                CONSTRAINT "PK_AxiPassportVerificationItems" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_AxiPassportVerificationItems_CandidatePassportSnapshots_CandidatePassportSnapshotId" FOREIGN KEY ("CandidatePassportSnapshotId") REFERENCES "CandidatePassportSnapshots" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_CandidateShortlistEntries_CandidatePassportSnapshotId_RecruiterEmail" ON "CandidateShortlistEntries" ("CandidatePassportSnapshotId", "RecruiterEmail");
            CREATE INDEX IF NOT EXISTS "IX_CandidateRecruiterNotes_CandidatePassportSnapshotId" ON "CandidateRecruiterNotes" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_CandidateAccessAuditEntries_CandidatePassportSnapshotId" ON "CandidateAccessAuditEntries" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportDocuments_CandidatePassportSnapshotId" ON "AxiPassportDocuments" ("CandidatePassportSnapshotId");
            CREATE INDEX IF NOT EXISTS "IX_AxiPassportVerificationItems_CandidatePassportSnapshotId" ON "AxiPassportVerificationItems" ("CandidatePassportSnapshotId");
            """);
    }

    await AxiHireSeedData.SeedAsync(hireContext);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseCors("AxiHireWeb");

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.MapGet("/api/health", () => Results.Ok(new
{
    product = "AxiHire",
    status = "Healthy",
    utc = DateTime.UtcNow
}));

app.MapPost("/api/auth/login", async (
    AxiHireLoginRequestDto request,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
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

    credential.LastLoginAt = DateTime.UtcNow;
    await hireContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(ToLoginDto(credential));
});

app.MapPost("/api/auth/reset-password", async (
    AxiHireResetPasswordRequestDto request,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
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

    return Results.Ok(ToLoginDto(credential));
});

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
});

app.MapGet("/api/candidates", async (
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await candidateService.GetCandidatesAsync(cancellationToken));
});

app.MapGet("/api/candidates/{candidateId:guid}", async (
    Guid candidateId,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var candidate = await candidateService.GetCandidateAsync(candidateId, cancellationToken);
    return candidate == null ? Results.NotFound() : Results.Ok(candidate);
});

app.MapGet("/api/passport/{axiCoreUserId:guid}", async (
    Guid axiCoreUserId,
    IAxiPassportService passportService,
    CancellationToken cancellationToken) =>
{
    var passport = await passportService.GetByAxiCoreUserIdAsync(axiCoreUserId, cancellationToken);
    return passport == null ? Results.NotFound() : Results.Ok(passport);
});

app.MapPost("/api/passport/{axiCoreUserId:guid}", async (
    Guid axiCoreUserId,
    SaveAxiPassportProfileRequestDto request,
    IAxiPassportService passportService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await passportService.SaveAsync(axiCoreUserId, request, cancellationToken));
});

app.MapGet("/api/passport/candidates/{candidateId:guid}/analytics", async (
    Guid candidateId,
    bool refresh,
    IAxiPassportAnalyticsService analyticsService,
    CancellationToken cancellationToken) =>
{
    var analytics = await analyticsService.GetByCandidateIdAsync(
        candidateId,
        refresh,
        cancellationToken);

    return analytics == null ? Results.NotFound() : Results.Ok(analytics);
});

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
});

app.MapGet("/api/jobs", async (
    Guid? candidateId,
    string? search,
    string? role,
    string? location,
    string? workMode,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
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
        appliedJobIds.Contains(job.Id))).ToList());
});

app.MapPost("/api/jobs/{jobId:guid}/applications", async (
    Guid jobId,
    ApplyJobRequestDto request,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
    var job = await hireContext.JobPostings
        .Include(x => x.RecruiterOrganization)
        .FirstOrDefaultAsync(x => x.Id == jobId && x.Status == "Open", cancellationToken);

    var candidate = await hireContext.CandidatePassportSnapshots
        .FirstOrDefaultAsync(x => x.Id == request.CandidateId, cancellationToken);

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
});

app.MapGet("/api/applications", async (
    Guid? candidateId,
    Guid? organizationId,
    AxiHireDbContext hireContext,
    CancellationToken cancellationToken) =>
{
    var query = hireContext.JobApplications
        .AsNoTracking()
        .Include(x => x.JobPosting)
        .ThenInclude(x => x.RecruiterOrganization)
        .Include(x => x.CandidatePassportSnapshot)
        .AsQueryable();

    if (candidateId.HasValue)
    {
        query = query.Where(x => x.CandidatePassportSnapshotId == candidateId.Value);
    }

    if (organizationId.HasValue)
    {
        query = query.Where(x => x.JobPosting.RecruiterOrganizationId == organizationId.Value);
    }

    var applications = await query
        .OrderByDescending(x => x.AppliedAt)
        .ToListAsync(cancellationToken);

    return Results.Ok(applications.Select(ToApplicationDto).ToList());
});

app.MapPost("/api/candidates/{candidateId:guid}/invites", async (
    Guid candidateId,
    CreateCandidateInviteRequestDto request,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var invite = await candidateService.CreateInviteAsync(candidateId, request, cancellationToken);
    return invite == null ? Results.NotFound() : Results.Ok(invite);
});

app.MapPost("/api/candidates/{candidateId:guid}/notes", async (
    Guid candidateId,
    SaveCandidateNoteRequestDto request,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.NoteText))
    {
        return Results.BadRequest(new { message = "Note text is required." });
    }

    var note = await candidateService.AddNoteAsync(candidateId, request, cancellationToken);
    return note == null ? Results.NotFound() : Results.Ok(note);
});

app.MapPost("/api/candidates/{candidateId:guid}/shortlist", async (
    Guid candidateId,
    ShortlistCandidateRequestDto request,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var updated = await candidateService.SetShortlistAsync(candidateId, request, cancellationToken);
    return updated ? Results.NoContent() : Results.NotFound();
});

app.MapGet("/api/verify/{verificationCode}", async (
    string verificationCode,
    ICandidateVerificationService candidateService,
    CancellationToken cancellationToken) =>
{
    var candidate = await candidateService.VerifyCandidateAccessAsync(verificationCode, cancellationToken);
    return candidate == null ? Results.NotFound() : Results.Ok(candidate);
});

app.Run();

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

static AxiHireLoginDto ToLoginDto(AxiHireUserCredential credential) => new()
{
    Role = credential.Role,
    UserName = credential.UserName,
    Email = credential.Email,
    DisplayName = credential.DisplayName,
    CandidateId = credential.CandidatePassportSnapshotId,
    OrganizationId = credential.RecruiterOrganizationId,
    MustChangePassword = credential.MustChangePassword
};

static string NormalizeLogin(string value) =>
    value.Trim().ToUpperInvariant();

static JobPostingDto ToJobDto(
    JobPosting job,
    CandidatePassportSnapshot? candidate,
    int applicationCount,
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
        Status = job.Status,
        PostedAt = job.PostedAt,
        ClosesAt = job.ClosesAt,
        ApplicationCount = applicationCount,
        HasApplied = hasApplied,
        MatchScore = candidate == null ? 0 : CalculateJobMatch(job, candidate)
    };
}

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
        Status = application.Status,
        MatchScore = application.MatchScore,
        CoverNote = application.CoverNote,
        AppliedAt = application.AppliedAt
    };
}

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

static bool Contains(string value, string? search)
{
    return !string.IsNullOrWhiteSpace(value) &&
        !string.IsNullOrWhiteSpace(search) &&
        value.Contains(search, StringComparison.OrdinalIgnoreCase);
}
