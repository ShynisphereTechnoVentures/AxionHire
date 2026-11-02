using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Infrastructure.Options;
using AxiForge.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AxiCore.Priority0.Tests;

public sealed class JudgeExecutionBoundaryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Visible_runs_return_output_and_custom_runs_omit_expected_answer(bool custom)
    {
        using var handler = new JudgeHandler();
        using var http = new HttpClient(handler);
        var judge = new Judge0Client(Options.Create(new Judge0Options { Enabled = true, BaseUrl = "http://judge.test/" }), NullLogger<Judge0Client>.Instance, http);
        var request = new CreateSubmissionRequestDto { SourceCode = "program", Language = "csharp", UseSampleOnly = true, CustomInput = custom ? "sample" : null };
        var result = await judge.ExecuteAsync(request, [new() { Input = "sample", ExpectedOutput = "expected" }], default);
        var test = Assert.Single(result.CaseResults);
        Assert.Equal("visible output", test.ActualOutput);
        Assert.Equal("sample", test.Input);
        Assert.Equal(custom ? null : "expected", test.ExpectedOutput);
        Assert.Equal(!custom, Assert.Single(handler.Requests).TryGetProperty("expected_output", out _));
    }
    [Fact]
    public async Task Hidden_test_errors_and_provider_tokens_are_not_returned_to_students()
    {
        using var handler = new JudgeHandler();
        using var http = new HttpClient(handler);
        var judge = new Judge0Client(Options.Create(new Judge0Options { Enabled = true, BaseUrl = "http://judge.test/" }), NullLogger<Judge0Client>.Instance, http);
        var request = new CreateSubmissionRequestDto { SourceCode = "program", Language = "csharp", TimeLimitMilliseconds = 750, MemoryLimitKb = 65536 };
        var result = await judge.ExecuteAsync(request, [new() { Input = "private-input", ExpectedOutput = "private-answer" }], default);
        Assert.Equal("Runtime Error", result.Status);
        var json = JsonSerializer.Serialize(result);
        Assert.DoesNotContain("private-input", json);
        Assert.DoesNotContain("private-answer", json);
        Assert.DoesNotContain("private-token", json);
        var sent = Assert.Single(handler.Requests);
        Assert.False(sent.GetProperty("enable_network").GetBoolean());
        Assert.Equal(.75, sent.GetProperty("cpu_time_limit").GetDouble());
        Assert.Equal(65536, sent.GetProperty("memory_limit").GetInt32());
        Assert.Equal(64, sent.GetProperty("max_file_size").GetInt32());
        Assert.Equal(64, sent.GetProperty("max_processes_and_or_threads").GetInt32());
    }

    [Fact]
    public void Clients_cannot_override_execution_limits_in_json()
    {
        var request = JsonSerializer.Deserialize<CreateSubmissionRequestDto>("""
            {"timeLimitMilliseconds":99999999,"memoryLimitKb":99999999}
            """, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(1000, request.TimeLimitMilliseconds);
        Assert.Equal(262144, request.MemoryLimitKb);
    }

    private sealed class JudgeHandler : HttpMessageHandler
    {
        public ConcurrentBag<JsonElement> Requests { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method == HttpMethod.Post)
            {
                Requests.Add(JsonSerializer.Deserialize<JsonElement>(await request.Content!.ReadAsStringAsync(ct)));
                return new(HttpStatusCode.Created) { Content = JsonContent.Create(new { token = "private-token" }) };
            }
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new
            {
                token = "private-token", status = new { id = 11, description = "Runtime Error (NZEC)" },
                stderr = "private-input private-answer", stdout = "visible output", time = "0.1", memory = 1234
            }) };
        }
    }
}
