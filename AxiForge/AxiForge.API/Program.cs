using System.Security.Claims;
using System.Text;
using AxiCore.Diagnostics;
using AxiCore.Persistence;
using AxiCore.Security;
using AxiForge.Application.DTOs.Assessments;
using AxiForge.Application.DTOs.Auth;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Infrastructure;
using AxiForge.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.Configure<SignedTokenOptions>(
    builder.Configuration.GetSection("SignedTokens"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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

builder.Services.AddAuthorization();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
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

var app = builder.Build();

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

    await context.Database.EnsureCreatedAsync();

    if (context.Database.IsNpgsql())
    {
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "InputFormat" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "OutputFormat" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "Constraints" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "Examples" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "Explanation" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "Tags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "StarterCodeByLanguage" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "TimeLimitMilliseconds" integer NOT NULL DEFAULT 1000;
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "MemoryLimitKb" integer NOT NULL DEFAULT 262144;
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "ClassTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "CompanyTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "ApprovalStatus" character varying(80) NOT NULL DEFAULT 'Approved';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "SubmittedForApprovalAt" timestamp with time zone NULL;
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "ApprovedAt" timestamp with time zone NULL;
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "ApprovedBy" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "CodingProblems" ADD COLUMN IF NOT EXISTS "RejectionReason" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingSubmissions" ADD COLUMN IF NOT EXISTS "LanguageId" integer NOT NULL DEFAULT 0;
            ALTER TABLE "CodingSubmissions" ADD COLUMN IF NOT EXISTS "RuntimeMilliseconds" double precision NOT NULL DEFAULT 0;
            ALTER TABLE "CodingSubmissions" ADD COLUMN IF NOT EXISTS "MemoryKb" integer NOT NULL DEFAULT 0;
            ALTER TABLE "CodingSubmissions" ADD COLUMN IF NOT EXISTS "Judge0Tokens" text NOT NULL DEFAULT '';
            ALTER TABLE "CodingSubmissions" ADD COLUMN IF NOT EXISTS "Judge0RawResult" text NOT NULL DEFAULT '';
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "ClassTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "CompanyTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "ApprovalStatus" character varying(80) NOT NULL DEFAULT 'Approved';
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "SubmittedForApprovalAt" timestamp with time zone NULL;
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "ApprovedAt" timestamp with time zone NULL;
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "ApprovedBy" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "RoadmapTemplates" ADD COLUMN IF NOT EXISTS "RejectionReason" text NOT NULL DEFAULT '';
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "ClassTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "CompanyTags" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "ApprovalStatus" character varying(80) NOT NULL DEFAULT 'Approved';
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "SubmittedForApprovalAt" timestamp with time zone NULL;
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "ApprovedAt" timestamp with time zone NULL;
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "ApprovedBy" character varying(256) NOT NULL DEFAULT '';
            ALTER TABLE "AssessmentTemplates" ADD COLUMN IF NOT EXISTS "RejectionReason" text NOT NULL DEFAULT '';
            CREATE TABLE IF NOT EXISTS "AdminAuditEntries" (
                "Id" uuid NOT NULL,
                "EntityType" character varying(80) NOT NULL,
                "EntityId" uuid NULL,
                "Action" character varying(80) NOT NULL,
                "Summary" character varying(500) NOT NULL,
                "ActorEmail" character varying(256) NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_AdminAuditEntries" PRIMARY KEY ("Id")
            );
            CREATE TABLE IF NOT EXISTS "TaxonomyItems" (
                "Id" uuid NOT NULL,
                "Type" character varying(40) NOT NULL,
                "Name" character varying(160) NOT NULL,
                "Slug" character varying(180) NOT NULL,
                "IsActive" boolean NOT NULL,
                "DisplayOrder" integer NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_TaxonomyItems" PRIMARY KEY ("Id")
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_TaxonomyItems_Type_Slug" ON "TaxonomyItems" ("Type", "Slug");
            CREATE INDEX IF NOT EXISTS "IX_AdminAuditEntries_EntityType_EntityId" ON "AdminAuditEntries" ("EntityType", "EntityId");
            """);
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AxiForgeWeb");
app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.MapGet("/api/health", () => Results.Ok(new
{
    product = "AxiForge",
    status = "Healthy",
    utc = DateTime.UtcNow
}));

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
});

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
});

app.MapPost("/api/auth/request-password-reset", async (
    PasswordResetRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return Results.BadRequest(new
        {
            message = "Email is required."
        });
    }

    var accepted = await authService.RequestPasswordResetAsync(request, cancellationToken);
    return accepted ? Results.Accepted() : Results.BadRequest();
});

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
});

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
});

app.MapPost("/api/auth/resend-confirmation", async (
    ResendEmailConfirmationRequestDto request,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Email))
    {
        return Results.BadRequest(new
        {
            message = "Email is required."
        });
    }

    var accepted = await authService.ResendEmailConfirmationAsync(request, cancellationToken);
    return accepted ? Results.Accepted() : Results.BadRequest();
});

app.MapPost("/api/auth/launch-login", async (
    string token,
    IAuthService authService,
    CancellationToken cancellationToken) =>
{
    var result = await authService.LoginFromLaunchAsync(token, cancellationToken);
    return result == null ? Results.Unauthorized() : Results.Ok(result);
});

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
});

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
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await codingPracticeService.SubmitAsync(accountId, request, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

app.MapGet("/api/coding/submissions/me", async (
    ClaimsPrincipal user,
    ICodingPracticeService codingPracticeService,
    CancellationToken cancellationToken) =>
{
    var userIdValue = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return Guid.TryParse(userIdValue, out var accountId)
        ? Results.Ok(await codingPracticeService.GetMySubmissionsAsync(accountId, cancellationToken))
        : Results.Unauthorized();
})
.RequireAuthorization(policy => policy.RequireRole("Student"));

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
