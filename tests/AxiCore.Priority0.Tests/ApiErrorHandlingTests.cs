using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AxiForge.Application.Interfaces;
using AxiHire.Application.Interfaces;
using AxiPlus.Application.DTOs.Practice;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AxiCore.Priority0.Tests;

public sealed class ApiErrorHandlingTests
{
    private const string SensitiveMessage = "private database host; Password=must-never-leak; internal-path";

    public static IEnumerable<object[]> FailureCases =>
        from product in new[] { "Plus", "Forge", "Hire" }
        from failure in new[] { "unexpected", "database", "concurrency", "forbidden", "bad-request" }
        select new object[] { product, failure };

    [Theory]
    [MemberData(nameof(FailureCases))]
    public Task Exceptions_produce_safe_problem_details_in_each_api(string product, string failure) => product switch
    {
        "Plus" => AssertFailureAsync<AxiPlus.API.ApiAssemblyMarker>(product, failure),
        "Forge" => AssertFailureAsync<AxiForge.API.ApiAssemblyMarker>(product, failure),
        "Hire" => AssertFailureAsync<AxiHire.API.ApiAssemblyMarker>(product, failure),
        _ => throw new ArgumentException(product)
    };

    private static async Task AssertFailureAsync<T>(string product, string failure) where T : class
    {
        Exception exception = failure switch
        {
            "database" => new DbUpdateException(SensitiveMessage),
            "concurrency" => new DbUpdateConcurrencyException(SensitiveMessage),
            "forbidden" => new UnauthorizedAccessException(SensitiveMessage),
            "bad-request" => new BadHttpRequestException(SensitiveMessage),
            _ => new InvalidOperationException(SensitiveMessage)
        };
        using var root = new SecurityApiFactory<T>();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            if (product == "Plus")
            {
                services.RemoveAll<IPracticeLaunchService>();
                services.AddScoped<IPracticeLaunchService>(_ => new FailingPracticeLaunch(exception));
            }
            else if (product == "Forge")
            {
                services.RemoveAll<ICodingPracticeService>();
                services.AddScoped<ICodingPracticeService>(_ => throw exception);
            }
            else
            {
                services.RemoveAll<IAxiPassportService>();
                services.AddScoped<IAxiPassportService>(_ => throw exception);
            }
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var path = product switch
        {
            "Plus" => "/api/practice-launch/lessons/11111111-1111-1111-1111-111111111111",
            "Forge" => "/api/coding/problems",
            _ => "/api/passport/11111111-1111-1111-1111-111111111111"
        };
        using var request = new HttpRequestMessage(product == "Plus" ? HttpMethod.Post : HttpMethod.Get,
            path + "?token=query-secret-must-not-appear");
        request.Headers.Authorization = SecurityApiFactories.Token("Admin");
        request.Headers.Accept.ParseAdd("text/html");
        using var response = await client.SendAsync(request);
        var expected = failure switch
        {
            "concurrency" => HttpStatusCode.Conflict,
            "forbidden" => HttpStatusCode.Forbidden,
            "bad-request" => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.InternalServerError
        };
        await AssertProblemAsync(response, expected);
    }

    [Theory]
    [InlineData("Plus")]
    [InlineData("Forge")]
    [InlineData("Hire")]
    public async Task Empty_errors_have_problem_details_and_successes_are_unchanged(string product)
    {
        using var factories = new SecurityApiFactories();
        var (client, _) = factories.Get(product);
        var protectedPath = product switch
        {
            "Plus" => "/api/users",
            "Forge" => "/api/dashboard/student/me",
            _ => "/api/passport/11111111-1111-1111-1111-111111111111"
        };
        using var anonymous = await client.GetAsync(protectedPath);
        await AssertProblemAsync(anonymous, HttpStatusCode.Unauthorized);
        using var forbiddenRequest = new HttpRequestMessage(HttpMethod.Get, protectedPath);
        forbiddenRequest.Headers.Authorization = SecurityApiFactories.Token("Employer");
        using var forbidden = await client.SendAsync(forbiddenRequest);
        await AssertProblemAsync(forbidden, HttpStatusCode.Forbidden);
        using var missingRequest = new HttpRequestMessage(HttpMethod.Get, "/api/route-that-does-not-exist");
        missingRequest.Headers.Authorization = SecurityApiFactories.Token("Admin");
        using var missing = await client.SendAsync(missingRequest);
        await AssertProblemAsync(missing, HttpStatusCode.NotFound);
        using var health = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("application/json", health.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("Plus")]
    [InlineData("Forge")]
    [InlineData("Hire")]
    public async Task Malformed_json_returns_client_error_without_internal_details(string product)
    {
        using var factories = new SecurityApiFactories();
        var (client, _) = factories.Get(product);
        using var response = await client.PostAsync("/api/auth/login", new StringContent("{", Encoding.UTF8, "application/json"));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Existing_business_response_contract_is_preserved()
    {
        using var factories = new SecurityApiFactories();
        var (client, _) = factories.Get("Plus");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/students/me/plans/premium");
        request.Headers.Authorization = SecurityApiFactories.Token("Student");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("verified payment", body.GetProperty("message").GetString());
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(SensitiveMessage, text);
        Assert.DoesNotContain("query-secret-must-not-appear", text);
        Assert.DoesNotContain("stackTrace", text, StringComparison.OrdinalIgnoreCase);
        using var json = JsonDocument.Parse(text);
        Assert.Equal((int)expected, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }

    private sealed class FailingPracticeLaunch(Exception exception) : IPracticeLaunchService
    {
        public Task<PracticeLaunchResponseDto> CreateLessonPracticeLaunchAsync(Guid studentUserId, Guid lessonId,
            CancellationToken cancellationToken = default) => Task.FromException<PracticeLaunchResponseDto>(exception);
    }
}
