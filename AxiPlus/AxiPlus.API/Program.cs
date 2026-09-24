using AxiCore.Api;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;
using AxiCore.Diagnostics;
using AxiPlus.Application.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using AxiPlus.API.Endpoints;
using AxiPlus.API.Services;
using AxiCore.Security;
using AxiCore.Persistence;
using Microsoft.OpenApi.Models;
using AxiPlus.Application.Interfaces;
using AxiPlus.Infrastructure.Services;
using AxiForge.Infrastructure.Data;
using AxiHire.Infrastructure;
using AxiHire.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using AxiPlus.API.Extensions;
using AxiPlus.API.Filters;
using AxiPlus.API.Seed;

var builder = WebApplication.CreateBuilder(args);
ProductionSecretGuard.Validate(builder.Environment.IsProduction(),
    ("Jwt:Key", builder.Configuration["Jwt:Key"], 48),
    ("SignedTokens:SigningKey", builder.Configuration["SignedTokens:SigningKey"], 48),
    ("ConnectionStrings:DefaultConnection", builder.Configuration.GetConnectionString("DefaultConnection"), 20),
    ("ConnectionStrings:AxiCoreDb", builder.Configuration.GetConnectionString("AxiCoreDb"), 20));

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter(level => level >= LogLevel.Warning);
builder.Logging.AddAxiCoreEnvironmentLogging(
    builder.Environment.ContentRootPath,
    "AxiPlus.API");

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var dataProtectionPath = ResolveDataProtectionKeysPath(builder, "AxiPlus.API");

Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("AxiPlus.API");

builder.Services.AddScoped<JwtService>();
builder.Services.AddHttpClient<RazorpayTestGateway>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<BatchAllocationService>();
builder.Services.AddTracedScoped<IDashboardService, DashboardService>();
builder.Services.AddTracedScoped<IModuleService, ModuleService>();
builder.Services.AddTracedScoped<IModuleExaminationService, ModuleExaminationService>();
builder.Services.AddTracedScoped<IAcademicOperationsService, AcademicOperationsService>();
builder.Services.AddTracedScoped<ICareerLifecycleService, CareerLifecycleService>();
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
               Encoding.UTF8.GetBytes(
                   builder.Configuration["Jwt:Key"]!))
       };
   });
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1",
        new OpenApiInfo
        {
            Title = "AxiPlus.API",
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

            In = ParameterLocation.Header,

            Description =
                "Enter JWT Token"
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
       {
           {
                new OpenApiSecurityScheme
               {
                    Reference =
                        new OpenApiReference
                       {
                            Type = ReferenceType.SecurityScheme,

                            Id = "Bearer"
                        }
                },

                Array.Empty<string>()
            }
        });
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

builder.Services.AddSignalR();
builder.Services.AddScoped<NotificationSaveInterceptor>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"))
        .AddInterceptors(services.GetRequiredService<NotificationSaveInterceptor>()));

builder.Services.AddDbContext<AxiCoreDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("AxiCoreDb")));

builder.Services.AddDbContext<AxiForgeDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("AxiForgeDb")));

builder.Services.AddAxiHireInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<FunctionTraceActionFilter>();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazor",
        policy =>
       {
           policy
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials()
               .WithOrigins(GetAllowedOrigins(
                   builder.Configuration,
                   "http://localhost:5089",
                   "http://localhost:5090",
                   "http://localhost:5092",
                   "http://localhost:5099",
                   "https://localhost:7246"));
       });
});

builder.Services.AddTracedScoped<ILessonService, LessonService>();

builder.Services.AddTracedScoped<ILessonLiveClassService, LessonLiveClassService>();

builder.Services.AddTracedScoped<IAssignmentService, AssignmentService>();

builder.Services.AddTracedScoped<IAttendanceService, AttendanceService>();

builder.Services.AddTracedScoped<IStudentPortalService, StudentPortalService>();

builder.Services.AddTracedScoped<IMentorPortalService, MentorPortalService>();

builder.Services.AddTracedScoped<IAdminPortalService, AdminPortalService>();

builder.Services.AddTracedScoped<IOperationsService, OperationsService>();
builder.Services.AddTracedScoped<ILessonEditorService, LessonEditorService>();
builder.Services.AddTracedScoped<IPracticeLaunchService, PracticeLaunchService>();
builder.Services.AddScoped<AxiCoreAccountProvisioningService>();
builder.Services.AddScoped<StudentContentAccess>();

builder.Services.AddAuthenticationRateLimiting();
builder.Services.AddApiErrorHandling();

var app = builder.Build();
app.UseApiErrorHandling();

if (builder.Configuration.GetValue("Database:InitializeOnStartup", true))
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    await dbContext.Database.MigrateAsync();

    var axiCoreDbContext = scope.ServiceProvider
        .GetRequiredService<AxiCoreDbContext>();

    await axiCoreDbContext.Database.EnsureCreatedAsync();

    if (axiCoreDbContext.Database.IsNpgsql())
    {
        await axiCoreDbContext.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "MustResetPassword" boolean NOT NULL DEFAULT false;
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "EmailConfirmed" boolean NOT NULL DEFAULT false;
            ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LastLoginAt" timestamp with time zone NULL;
            ALTER TABLE "Roles" ADD COLUMN IF NOT EXISTS "AxiPlusLegacyId" integer NULL;
            """);
    }

    await AxiPlusUserTableMigration.EnsureAsync(
        dbContext,
        axiCoreDbContext,
        CancellationToken.None);

    await AxiCoreFinancialMigration.EnsureAndBackfillAsync(
        dbContext, axiCoreDbContext, CancellationToken.None);

    if (dbContext.Database.IsNpgsql())
    {
        await dbContext.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Students" ALTER COLUMN "BatchId" DROP NOT NULL;
            ALTER TABLE "Tracks" ADD COLUMN IF NOT EXISTS "Priority" integer NOT NULL DEFAULT 0;
            ALTER TABLE "Tracks" ADD COLUMN IF NOT EXISTS "TargetJobRoles" character varying(500) NOT NULL DEFAULT '';
            ALTER TABLE "Tracks" ADD COLUMN IF NOT EXISTS "CourseDuration" character varying(80) NOT NULL DEFAULT '';
            """);
    }

    // Forge and Hire schemas are initialized by their owning APIs or deployment migrations.

    var seedDataMode = builder.Configuration["SeedData:Mode"];
    var seedDataDisabled = string.Equals(
        seedDataMode,
        "None",
        StringComparison.OrdinalIgnoreCase);

    if (!seedDataDisabled)
    {
        await AxiPlusCatalogSeeder.SeedAsync(
            dbContext,
            CancellationToken.None);

        await AxiPlusCurriculumTimetableSeeder.SeedAsync(
            dbContext,
            CancellationToken.None);
    }

    await AxiPlusDemoDataSeeder.SeedAsync(
        dbContext,
        axiCoreDbContext,
        seedDataMode,
        CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseForwardedHeaders();
app.UseCors("AllowBlazor");

app.UseAuthentication();

app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/api/health", () => Results.Ok(new
{
    product = "AxiPlus",
    status = "Healthy",
    utc = DateTime.UtcNow
})).AllowAnonymous();

app.MapUserEndpoints();
app.MapTrackEndpoints();
app.MapStudentEndpoints();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapModuleEndpoints();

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
