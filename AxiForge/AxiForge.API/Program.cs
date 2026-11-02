using AxiCore.Api;
using System.Security.Claims;
using System.Text;
using AxiCore.Diagnostics;
using AxiCore.Persistence;
using AxiCore.Security;
using AxiForge.Application.DTOs.Assessments;
using AxiForge.Application.DTOs.Auth;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.API.Seed;
using AxiForge.Infrastructure;
using AxiForge.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
ProductionSecretGuard.Validate(builder.Environment.IsProduction(),
    ("Jwt:Key", builder.Configuration["Jwt:Key"], 48),
    ("SignedTokens:SigningKey", builder.Configuration["SignedTokens:SigningKey"], 48),
    ("ConnectionStrings:AxiForgeDb", builder.Configuration.GetConnectionString("AxiForgeDb"), 20),
    ("ConnectionStrings:AxiCoreDb", builder.Configuration.GetConnectionString("AxiCoreDb"), 20),
    ("Judge0:ApiKey", builder.Configuration.GetValue<bool>("Judge0:Enabled") ? builder.Configuration["Judge0:ApiKey"] : "disabled-judge-provider", 16));

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter(level => level >= LogLevel.Warning);
builder.Logging.AddAxiCoreEnvironmentLogging(
    builder.Environment.ContentRootPath,
    "AxiForge.API");

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

var dataProtectionPath = ResolveDataProtectionKeysPath(builder, "AxiForge.API");

Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("AxiForge.API");

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "AxiForge.API",
        Version = "v1"
    });

    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

builder.Services.AddAxiForgeInfrastructure(builder.Configuration);
builder.Services.AddHostedService<AxiForge.API.Workers.SubmissionWorker>();
builder.Services.Configure<SignedTokenOptions>(
    builder.Configuration.GetSection("SignedTokens"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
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
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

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
    options.AddPolicy("AxiForgeWeb", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithOrigins(GetAllowedOrigins(
                builder.Configuration,
                "http://localhost:5242",
                "https://localhost:7110",
                "http://localhost:5290",
                "http://localhost:5055"));
    });
});

builder.Services.AddAuthenticationRateLimiting();
builder.Services.AddApiErrorHandling();

var app = builder.Build();
app.UseApiErrorHandling();

if (builder.Configuration.GetValue("Database:InitializeOnStartup", true))
using (var scope = app.Services.CreateScope())
{
    var coreContext = scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>();
    var context = scope.ServiceProvider.GetRequiredService<AxiForgeDbContext>();
    await coreContext.Database.EnsureCreatedAsync();

    if (coreContext.Database.IsNpgsql())
    {
        await coreContext.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "MustResetPassword" boolean NOT NULL DEFAULT false;
            """);
    }

    await LegacyMigrationAdopter.MigrateAsync(context, "20260821060421_InitialAxiForgeSchema", "CodingProblems");
    await AxiForgePracticeSeeder.SeedAsync(context);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AxiForgeWeb");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseHttpsRedirection();

app.MapGet("/api/health", () => Results.Ok(new
{
    product = "AxiForge",
    status = "Healthy",
    utc = DateTime.UtcNow
})).AllowAnonymous();

app.MapPost("/api/auth/register", async (
    RegisterRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    await Task.CompletedTask;
    return Results.BadRequest(new
    {
        message = "Student registration is handled from AxiPlus. Choose Basic, Training, or Premium there to activate AxiForge access."
    });
}).AllowAnonymous();

app.MapPost("/api/auth/login", async (
    LoginRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new
        {
            message = "Email and password are required."
        });
    }

    try
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        return result == null ? Results.Unauthorized() : Results.Ok(result);
    }
    catch (UnauthorizedAccessException ex)
    {
        return Results.Json(new
        {
            message = ex.Message
        }, statusCode: StatusCodes.Status401Unauthorized);
    }
}).AllowAnonymous();

app.MapPost("/api/auth/request-password-reset", async (
    PasswordResetRequestDto request,
    IAuthService authService,
    Microsoft.Extensions.Options.IOptions<AxiForge.Infrastructure.Options.EmailDeliveryOptions> emailOptions,
    CancellationToken cancellationToken) =>
{
    if (!emailOptions.Value.Mode.Equals("Smtp", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(emailOptions.Value.Smtp.Host))
        return Results.Problem("Email delivery is currently unavailable.", statusCode: StatusCodes.Status503ServiceUnavailable);

    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return Results.BadRequest(new
        {
            message = "Email is required."
        });
    }

    var accepted = await authService.RequestPasswordResetAsync(request, cancellationToken);
    return accepted ? Results.Accepted() : Results.BadRequest();
}).AllowAnonymous();

app.MapPost("/api/auth/reset-password", async (
    CompletePasswordResetRequestDto request, IAuthService authService, CancellationToken cancellationToken) =>
    await authService.CompletePasswordResetAsync(request, cancellationToken)
        ? Results.Ok(new { message = "Password reset complete. Please sign in." })
        : Results.BadRequest(new { message = "Invalid or expired reset link, or password does not meet requirements." }))
    .AllowAnonymous();

app.MapPost("/api/auth/first-login-reset", async (
    FirstLoginPasswordResetRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.TemporaryPassword) ||
        string.IsNullOrWhiteSpace(request.NewPassword))
    {
        return Results.BadRequest(new
        {
            message = "Email, temporary password, and new password are required."
        });
    }

    var accepted = await authService.ResetFirstLoginPasswordAsync(request, cancellationToken);
    return accepted
        ? Results.Ok(new { message = "Password reset complete. Please login with your new password." })
        : Results.BadRequest(new { message = "Temporary password reset failed." });
}).AllowAnonymous();

app.MapPost("/api/auth/confirm-email", async (
    ConfirmEmailRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Token))
    {
        return Results.BadRequest(new
        {
            message = "Confirmation token is required."
        });
    }

    var confirmed = await authService.ConfirmEmailAsync(request, cancellationToken);
    return confirmed ? Results.Ok(new { confirmed = true }) : Results.BadRequest(new { confirmed = false });
}).AllowAnonymous();

app.MapPost("/api/auth/resend-confirmation", async (
    ResendEmailConfirmationRequestDto request,
    IAuthService authService,
    Microsoft.Extensions.Options.IOptions<AxiForge.Infrastructure.Options.EmailDeliveryOptions> emailOptions,
    CancellationToken cancellationToken) =>
{
    if (!emailOptions.Value.Mode.Equals("Smtp", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(emailOptions.Value.Smtp.Host))
        return Results.Problem("Email delivery is currently unavailable.", statusCode: StatusCodes.Status503ServiceUnavailable);

    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return Results.BadRequest(new
        {
            message = "Email is required."
        });
    }

    var accepted = await authService.ResendEmailConfirmationAsync(request, cancellationToken);
    return accepted ? Results.Accepted() : Results.BadRequest();
}).AllowAnonymous();

app.MapPost("/api/auth/launch-login", async (
    string token,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    var result = await authService.LoginFromLaunchAsync(token, cancellationToken);
    return result == null ? Results.Unauthorized() : Results.Ok(result);
}).AllowAnonymous();

app.MapGet("/api/dashboard/student/me", async (
    ClaimsPrincipal user,
    IStudentDashboardService dashboardService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await dashboardService.GetDashboardAsync(accountId, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/practice/launch", (
    string token,
    ILaunchTokenService launchTokenService) =>
{
    var result = launchTokenService.Validate(token);
    return result.IsValid ? Results.Ok(result) : Results.BadRequest(result);
}).AllowAnonymous();

app.MapGet("/api/coding/problems", async (
    string? topic,
    string? difficulty,
    string? search,
    ICodingPracticeService codingPracticeService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await codingPracticeService.GetProblemsAsync(topic, difficulty, search, cancellationToken));
});

app.MapGet("/api/coding/problems/{problemId:guid}", async (
    Guid problemId,
    ICodingPracticeService codingPracticeService,
    CancellationToken cancellationToken) =>
{
    var problem = await codingPracticeService.GetProblemAsync(problemId, cancellationToken);
    return problem == null ? Results.NotFound() : Results.Ok(problem);
});

app.MapPost("/api/coding/submissions", async (
    CreateSubmissionRequestDto request,
    ClaimsPrincipal user,
    ICodingPracticeService codingPracticeService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!Guid.TryParse(userIdValue, out var accountId)) return Results.Unauthorized();
    try
    {
        var result = await codingPracticeService.SubmitAsync(accountId, request, cancellationToken);
        return Results.Accepted($"/api/coding/submissions/{result.Id}", result);
    }
    catch (ArgumentException ex) { return Results.Problem(statusCode: 400, title: ex.Message); }
    catch (KeyNotFoundException) { return Results.NotFound(); }
    catch (SubmissionConflictException ex) { return Results.Problem(statusCode: 409, title: ex.Message); }
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/coding/submissions/{submissionId:guid}", async (Guid submissionId, ClaimsPrincipal user,
    ICodingPracticeService service, CancellationToken ct) =>
{
    if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Results.Unauthorized();
    var result = await service.GetSubmissionAsync(accountId, submissionId, ct);
    return result == null ? Results.NotFound() : Results.Ok(result);
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/coding/execution-status", (Microsoft.Extensions.Options.IOptions<AxiForge.Infrastructure.Options.Judge0Options> options) =>
    Results.Ok(new CodingExecutionStatusDto { Configured = options.Value.Enabled && !string.IsNullOrWhiteSpace(options.Value.BaseUrl) }))
    .RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/coding/submissions/me", async (
    Guid? problemId,
    ClaimsPrincipal user,
    ICodingPracticeService codingPracticeService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await codingPracticeService.GetMySubmissionsAsync(accountId, cancellationToken, problemId))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/coding/bookmarks", async (ClaimsPrincipal user, AxiForgeDbContext context, CancellationToken ct) =>
{
    if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Results.Unauthorized();
    return Results.Ok(await context.CodingProblemBookmarks.AsNoTracking().Where(x => x.AccountId == accountId).OrderByDescending(x => x.CreatedAt).Select(x => x.ProblemId).ToListAsync(ct));
}).RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapPut("/api/coding/problems/{problemId:guid}/bookmark", async (Guid problemId, ClaimsPrincipal user, AxiForgeDbContext context, CancellationToken ct) =>
{
    if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Results.Unauthorized();
    if (!await context.CodingProblems.AnyAsync(x => x.Id == problemId && x.IsPublished, ct)) return Results.NotFound();
    var row = await context.CodingProblemBookmarks.SingleOrDefaultAsync(x => x.AccountId == accountId && x.ProblemId == problemId, ct);
    if (row is null) context.CodingProblemBookmarks.Add(new AxiForge.Domain.Entities.CodingProblemBookmark { AccountId = accountId, ProblemId = problemId }); else context.CodingProblemBookmarks.Remove(row);
    await context.SaveChangesAsync(ct); return Results.Ok(new { bookmarked = row is null });
}).RequireAuthorization(policy => policy.RequireRole("Student"));
app.MapGet("/api/roadmaps", async (
    IRoadmapService roadmapService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await roadmapService.GetTemplatesAsync(cancellationToken));
});

app.MapGet("/api/roadmaps/{roadmapId:guid}", async (
    Guid roadmapId,
    IRoadmapService roadmapService,
    CancellationToken cancellationToken) =>
{
    var roadmap = await roadmapService.GetTemplateAsync(roadmapId, cancellationToken);
    return roadmap == null ? Results.NotFound() : Results.Ok(roadmap);
});

app.MapPost("/api/roadmaps/{roadmapId:guid}/enroll", async (
    Guid roadmapId,
    ClaimsPrincipal user,
    IRoadmapService roadmapService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await roadmapService.EnrollAsync(accountId, roadmapId, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/roadmaps/me", async (
    ClaimsPrincipal user,
    IRoadmapService roadmapService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await roadmapService.GetMyRoadmapsAsync(accountId, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/assessments", async (
    IAssessmentService assessmentService,
    CancellationToken cancellationToken) =>
{
    return Results.Ok(await assessmentService.GetTemplatesAsync(cancellationToken));
});

app.MapGet("/api/assessments/{assessmentId:guid}", async (
    Guid assessmentId,
    IAssessmentService assessmentService,
    CancellationToken cancellationToken) =>
{
    var assessment = await assessmentService.GetTemplateAsync(assessmentId, cancellationToken);
    return assessment == null ? Results.NotFound() : Results.Ok(assessment);
});

app.MapPost("/api/assessments/{assessmentId:guid}/start", async (
    Guid assessmentId, ClaimsPrincipal user, IAssessmentService assessmentService, CancellationToken cancellationToken) =>
{
    var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(value, out var accountId)
        ? Results.Ok(await assessmentService.StartAsync(accountId, assessmentId, cancellationToken))
        : Results.Unauthorized();
}).RequireAuthorization(policy => policy.RequireRole("Student"));
app.MapPost("/api/assessments/submit", async (
    SubmitAssessmentRequestDto request,
    ClaimsPrincipal user,
    IAssessmentService assessmentService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await assessmentService.SubmitAsync(accountId, request, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/assessments/results/me", async (
    ClaimsPrincipal user,
    IAssessmentService assessmentService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await assessmentService.GetMyResultsAsync(accountId, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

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
