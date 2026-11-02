using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using AxiCore.Persistence;
using AxiForge.Infrastructure.Data;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace AxiCore.Priority0.Tests;

public sealed class ApiAuthorizationTests : IClassFixture<SecurityApiFactories>
{
    private readonly SecurityApiFactories factories;
    public ApiAuthorizationTests(SecurityApiFactories factories) => this.factories = factories;

    [Theory]
    [InlineData("Plus")]
    [InlineData("Forge")]
    [InlineData("Hire")]
    public async Task Every_non_public_endpoint_rejects_anonymous_requests(string product)
    {
        var (client, services) = factories.Get(product);
        var endpoints = services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        Assert.NotEmpty(endpoints);
        foreach (var endpoint in endpoints)
        {
            if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null) continue;
            var route = Materialize(endpoint.RoutePattern.RawText!);
            foreach (var method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
            {
                using var request = new HttpRequestMessage(new HttpMethod(method), route);
                if (method is "POST" or "PUT" or "PATCH") request.Content = JsonContent.Create(new { });
                using var response = await client.SendAsync(request);
                Assert.True(response.StatusCode == HttpStatusCode.Unauthorized,
                    $"{product} {method} {route}: expected 401, received {(int)response.StatusCode}");
            }
        }
    }

    [Theory]
    [InlineData("Plus", "POST /api/Auth/login|POST /api/Auth/first-login-reset|GET /api/career/certificates/verify/{code}|GET /api/health|POST /api/students/register|POST /api/payments/razorpay-test/webhook")]
    [InlineData("Forge", "GET /api/health|POST /api/auth/register|POST /api/auth/login|POST /api/auth/request-password-reset|POST /api/auth/reset-password|POST /api/auth/first-login-reset|POST /api/auth/confirm-email|POST /api/auth/resend-confirmation|POST /api/auth/launch-login|GET /api/practice/launch")]
    [InlineData("Hire", "GET /api/health|POST /api/auth/login|POST /api/auth/register-recruiter|POST /api/auth/reset-password|GET /api/jobs|GET /api/verify/{verificationCode}|POST /api/internal/integration-events")]
    public void Anonymous_exceptions_match_reviewed_allowlist(string product, string expected)
    {
        var (_, services) = factories.Get(product);
        var actual = services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(x => x.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(x => x.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                .Select(method => $"{method} /{x.RoutePattern.RawText!.Trim('/')}"))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.Equal(expected.Split('|').OrderBy(x => x, StringComparer.OrdinalIgnoreCase), actual,
            StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("Plus", "POST", "/api/users", "Student")]
    [InlineData("Plus", "POST", "/api/guardians/links", "Guardian")]
    [InlineData("Plus", "GET", "/api/guardians/links", "Guardian")]
    [InlineData("Plus", "GET", "/api/guardians/me/students", "Student")]
    [InlineData("Plus", "GET", "/api/students/me/payments", "Guardian")]
    [InlineData("Hire", "POST", "/api/applications/11111111-1111-1111-1111-111111111111/interview/google-calendar", "Student")]
    [InlineData("Plus", "POST", "/api/users", "Admin")]
    [InlineData("Plus", "GET", "/api/users", "Student")]
    [InlineData("Plus", "POST", "/api/Module", "Student")]
    [InlineData("Plus", "DELETE", "/api/Module/1", "Student")]
    [InlineData("Plus", "POST", "/api/Lesson", "Student")]
    [InlineData("Plus", "POST", "/api/tracks", "Student")]
    [InlineData("Plus", "GET", "/api/Lesson/module/1", "Student")]
    [InlineData("Plus", "GET", "/api/Lesson/11111111-1111-1111-1111-111111111111", "Student")]
    [InlineData("Plus", "GET", "/api/LessonLiveClass/lesson/11111111-1111-1111-1111-111111111111", "Student")]
    [InlineData("Hire", "GET", "/api/passport/11111111-1111-1111-1111-111111111111", "Student")]
    [InlineData("Hire", "POST", "/api/passport/11111111-1111-1111-1111-111111111111", "Employer")]
    [InlineData("Hire", "GET", "/api/passport/users/11111111-1111-1111-1111-111111111111/analytics?refresh=false", "Employer")]
    public async Task Signed_in_wrong_role_is_forbidden(string product, string method, string route, string role)
    {
        var (client, _) = factories.Get(product);
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        request.Headers.Authorization = SecurityApiFactories.Token(role);
        if (method == "POST") request.Content = JsonContent.Create(new { });
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("Plus")]
    [InlineData("Forge")]
    [InlineData("Hire")]
    public async Task Health_is_public_and_documentation_is_unmapped_outside_development(string product)
    {
        var (client, services) = factories.Get(product);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
        var endpoints = services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        Assert.DoesNotContain(endpoints, x => x.RoutePattern.RawText!.Contains("demo-logins"));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/swagger/index.html");
        request.Headers.Authorization = SecurityApiFactories.Token("Admin");
        Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Compare_rejects_other_organizations_jobs_and_unshared_candidates()
    {
        var (client, services) = factories.Get("Hire");
        var organizationId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        using (var scope = services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
            db.JobPostings.Add(new JobPosting { Id = jobId, RecruiterOrganizationId = organizationId });
            db.CandidatePassportSnapshots.Add(new CandidatePassportSnapshot
            {
                Id = candidateId, AxiCoreUserId = Guid.NewGuid(), EmployerProfileSharingConsent = false
            });
            await db.SaveChangesAsync();
        }
        foreach (var callerOrganization in new[] { Guid.NewGuid(), organizationId })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/jobs/{jobId}/compare");
            request.Headers.Authorization = SecurityApiFactories.Token("Employer", callerOrganization);
            request.Content = JsonContent.Create(new { candidateIds = new[] { candidateId } });
            Assert.Equal(HttpStatusCode.NotFound, (await client.SendAsync(request)).StatusCode);
        }
    }

    [Fact]
    public async Task Superadmin_can_list_users()
    {
        var (client, _) = factories.Get("Plus");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        request.Headers.Authorization = SecurityApiFactories.Token("SuperAdmin");
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
    }

    [Theory]
    [InlineData("Student", "details", "GET")]
    [InlineData("Student", "start", "POST")]
    [InlineData("Student", "complete", "POST")]
    [InlineData("MainMentor", "start", "POST")]
    [InlineData("AssistantMentor", "complete", "POST")]
    public async Task Unassigned_users_cannot_read_or_change_student_lessons(string role, string action, string method)
    {
        var (client, _) = factories.Get("Plus");
        var student = role == "Student" ? "me" : Guid.NewGuid().ToString();
        using var request = new HttpRequestMessage(new HttpMethod(method),
            $"/api/lesson/student/{student}/{action}/{Guid.NewGuid()}");
        request.Headers.Authorization = SecurityApiFactories.Token(role);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(request)).StatusCode);
    }
    [Fact]
    public async Task Plan_changes_cannot_grant_access_or_reset_billing()
    {
        var (client, services) = factories.Get("Plus");
        for (var i = 0; i < 2; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/students/me/plans/premium");
            request.Headers.Authorization = SecurityApiFactories.Token("Student");
            Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(request)).StatusCode);
        }
        using var scope = services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<AppDbContext>().StudentBillingAccounts.ToListAsync());
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<AxiCoreDbContext>().UserProductAccess.ToListAsync());
    }

    [Theory]
    [InlineData("Plus")]
    [InlineData("Forge")]
    [InlineData("Hire")]
    public async Task Purpose_tokens_cannot_authenticate_api_requests(string product)
    {
        var (client, _) = factories.Get(product);
        var token = new JwtSecurityToken("security-tests", "security-tests",
            new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim("purpose", "password-reset") },
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecurityApiFactories.Key)),
                SecurityAlgorithms.HmacSha256));
        using var request = new HttpRequestMessage(HttpMethod.Get, product == "Plus" ? "/api/modules" :
            product == "Forge" ? "/api/coding/problems" : "/api/candidates");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Authentication_requests_are_throttled()
    {
        using var isolated = new SecurityApiFactory<AxiForge.API.ApiAssemblyMarker>();
        using var client = isolated.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        for (var i = 0; i < 20; i++)
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" })).StatusCode);
    }
    private static string Materialize(string route) => "/" + Regex.Replace(route.Trim('/'), @"\{([^}]+)\}", match =>
    {
        var parameter = match.Groups[1].Value;
        if (parameter.Contains(":guid")) return "11111111-1111-1111-1111-111111111111";
        if (parameter.Contains(":int")) return "1";
        if (parameter.Contains("lessonId", StringComparison.OrdinalIgnoreCase)) return "11111111-1111-1111-1111-111111111111";
        return "test";
    });
}

public sealed class SecurityApiFactories : IDisposable
{
    internal const string Key = "security-tests-only-signing-key-with-at-least-sixty-four-characters-123456";
    private readonly SecurityApiFactory<AxiPlus.API.ApiAssemblyMarker> plus = new();
    private readonly SecurityApiFactory<AxiForge.API.ApiAssemblyMarker> forge = new();
    private readonly SecurityApiFactory<AxiHire.API.ApiAssemblyMarker> hire = new();
    private readonly Dictionary<string, (HttpClient, IServiceProvider)> clients = new();

    public (HttpClient Client, IServiceProvider Services) Get(string product)
    {
        if (clients.TryGetValue(product, out var existing)) return existing;
        var options = new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false };
        var result = product switch
        {
            "Plus" => (plus.CreateClient(options), plus.Services),
            "Forge" => (forge.CreateClient(options), forge.Services),
            "Hire" => (hire.CreateClient(options), hire.Services),
            _ => throw new ArgumentException(product)
        };
        clients.Add(product, result);
        return result;
    }

    public static AuthenticationHeaderValue Token(string role, Guid? organizationId = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new(ClaimTypes.Role, role) };
        if (organizationId.HasValue) claims.Add(new("organization_id", organizationId.Value.ToString()));
        var token = new JwtSecurityToken("security-tests", "security-tests", claims, expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256));
        return new("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    public void Dispose()
    {
        foreach (var (client, _) in clients.Values) client.Dispose();
        plus.Dispose(); forge.Dispose(); hire.Dispose();
    }
}

internal sealed class SecurityApiFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint> where TEntryPoint : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:InitializeOnStartup", "false");
        builder.UseSetting("SubmissionQueue:Enabled", "false");
        builder.UseSetting("PassportSynchronization:WorkerEnabled", "false");
        builder.UseSetting("Jwt:Key", SecurityApiFactories.Key);
        builder.UseSetting("Jwt:Issuer", "security-tests");
        builder.UseSetting("Jwt:Audience", "security-tests");
        builder.UseSetting("DataProtection:KeysPath", Path.Combine(Path.GetTempPath(), "axicore-security-tests-keys"));
        builder.ConfigureServices(services =>
        {
            ReplaceDb<AppDbContext>(services);
            ReplaceDb<AxiCoreDbContext>(services);
            ReplaceDb<AxiForgeDbContext>(services);
            ReplaceDb<AxiHireDbContext>(services);
        });
    }

    private static void ReplaceDb<TContext>(IServiceCollection services) where TContext : DbContext
    {
        services.RemoveAll<TContext>();
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        var name = Guid.NewGuid().ToString();
        services.AddDbContext<TContext>(options => options.UseInMemoryDatabase(name));
    }
}
