using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AxiCore.Diagnostics;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AxiForge.Infrastructure.Services;

public sealed class Judge0Client : IJudge0Client
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly Judge0Options _options;
    private readonly ILogger<Judge0Client> _logger;
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Initializes a new instance of Judge0Client.
    /// </summary>
    public Judge0Client(
        IOptions<Judge0Options> options,
        ILogger<Judge0Client> logger,
        HttpClient? httpClient = null)
    {
        _options = options.Value;
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(20);
        _httpClient.MaxResponseContentBufferSize = 1_048_576;
    }

    /// <summary>
    /// Executes a coding submission through Judge0 when configured; otherwise returns an unavailable verdict without grading.
    /// Returns aggregate verdict data with runtime, memory, token, and error details captured for storage.
    /// </summary>
    public async Task<CodingSubmissionDto> ExecuteAsync(
        CreateSubmissionRequestDto request,
        IReadOnlyList<CodingTestCaseDto> testCases,
        CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(Judge0Client), nameof(ExecuteAsync));
        try
        {
            if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.BaseUrl))
            {
                return ExecuteLocal(request, testCases);
            }

            if (!TryGetLanguageId(request.Language, out var languageId))
            {
                return new CodingSubmissionDto
                {
                    Language = request.Language,
                    LanguageId = 0,
                    Status = "Unsupported Language",
                    Output = $"Language '{request.Language}' is not mapped to a Judge0 language id.",
                    Error = "Unsupported language.",
                    PassedTests = 0,
                    TotalTests = testCases.Count
                };
            }

            var httpClient = CreateHttpClient();
            var results = new Judge0SubmissionResult[testCases.Count];
            await Parallel.ForEachAsync(Enumerable.Range(0, testCases.Count),
                new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
                async (index, ct) =>
                {
                    var token = await CreateSubmissionAsync(httpClient, request, testCases[index], languageId, ct);
                    results[index] = await PollSubmissionAsync(httpClient, token, request.UseSampleOnly, ct);
                });

            var passed = results.Count(IsAccepted);
            var total = testCases.Count;
            var accepted = total > 0 && passed == total;
            var firstFailure = results.FirstOrDefault(x => !IsAccepted(x));
            var outputLines = results.Select((x, index) =>
                $"Case {index + 1}: {Verdict(x)} {BuildRuntimeSummary(x)}".Trim());

            return new CodingSubmissionDto
            {
                Language = request.Language,
                LanguageId = languageId,
                Status = accepted ? "Accepted" : Verdict(firstFailure),
                Output = string.Join(Environment.NewLine, outputLines),
                Error = request.UseSampleOnly || firstFailure?.Status?.Id == 6
                    ? BuildError(firstFailure)
                    : firstFailure == null ? "" : "A hidden test did not pass. Hidden test input and output are private.",
                RuntimeMilliseconds = results.Sum(GetRuntimeMilliseconds),
                MemoryKb = results.Length == 0 ? 0 : results.Max(x => x.Memory ?? 0),
                PassedTests = passed,
                TotalTests = total,
                CaseResults = request.UseSampleOnly ? results.Select((x, i) => new SubmissionCaseResultDto
                {
                    Number = i + 1, Status = request.CustomInput != null && IsAccepted(x) ? "Run Completed" : Verdict(x),
                    Input = testCases[i].Input, ExpectedOutput = request.CustomInput != null ? null : testCases[i].ExpectedOutput,
                    ActualOutput = x.Stdout ?? "", Error = BuildError(x), RuntimeMilliseconds = GetRuntimeMilliseconds(x), MemoryKb = x.Memory ?? 0
                }).ToList() : [],
                Judge0Tokens = string.Join(",", results.Select(x => x.Token).Where(x => !string.IsNullOrWhiteSpace(x))),
                Judge0RawResult = JsonSerializer.Serialize(results, JsonOptions)
            };
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Determines whether is accepted for Judge0Client.
    /// </summary>
    private static bool IsAccepted(Judge0SubmissionResult result) => result.Status?.Id == 3;

    private static string Verdict(Judge0SubmissionResult? result) => result?.Status?.Id switch
    {
        0 => "Polling Timeout", 3 => "Accepted", 4 => "Wrong Answer", 5 => "Time Limit Exceeded",
        6 => "Compilation Error", >= 7 and <= 12 => "Runtime Error", 13 => "Internal Error",
        14 => "Execution Format Error", _ => "Judge Error"
    };

    /// <summary>
    /// Builds runtime summary for Judge0Client.
    /// </summary>
    private static string BuildRuntimeSummary(Judge0SubmissionResult result)
    {
        var runtime = GetRuntimeMilliseconds(result);
        var memory = result.Memory ?? 0;
        return runtime > 0 || memory > 0 ? $"({runtime:0.##} ms, {memory} KB)" : string.Empty;
    }

    /// <summary>
    /// Builds error for Judge0Client.
    /// </summary>
    private static string BuildError(Judge0SubmissionResult? result)
    {
        if (result == null)
        {
            return string.Empty;
        }

        return FirstNonEmpty(result.CompileOutput, result.Stderr, result.Message);
    }

    /// <summary>
    /// Performs the first non empty operation for Judge0Client.
    /// </summary>
    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? string.Empty;

    /// <summary>
    /// Retrieves runtime milliseconds for Judge0Client.
    /// </summary>
    private static double GetRuntimeMilliseconds(Judge0SubmissionResult result)
    {
        if (double.TryParse(result.Time, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            return seconds * 1000;
        }

        return 0;
    }

    /// <summary>
    /// Creates http client for Judge0Client.
    /// </summary>
    private HttpClient CreateHttpClient()
    {
        var httpClient = _httpClient;
        if (httpClient.BaseAddress == null)
            httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");

        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            if (!httpClient.DefaultRequestHeaders.Contains(_options.ApiKeyHeaderName))
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
                _options.ApiKeyHeaderName,
                _options.ApiKey);
        }

        return httpClient;
    }

    /// <summary>
    /// Creates submission for Judge0Client.
    /// </summary>
    private async Task<string> CreateSubmissionAsync(
        HttpClient httpClient,
        CreateSubmissionRequestDto request,
        CodingTestCaseDto testCase,
        int languageId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "submissions?base64_encoded=false&wait=false",
            new Judge0SubmissionRequest(
                request.SourceCode,
                languageId,
                testCase.Input,
                request.CustomInput != null ? null : testCase.ExpectedOutput,
                Math.Clamp(request.TimeLimitMilliseconds, 100, 10_000) / 1000d,
                Math.Clamp(request.TimeLimitMilliseconds, 100, 10_000) / 1000d * 3 + 2,
                Math.Clamp(request.MemoryLimitKb, 16_384, 524_288)),
            JsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<Judge0CreatedSubmission>(
            JsonOptions,
            cancellationToken);

        return created?.Token ?? throw new InvalidOperationException("Judge0 did not return a submission token.");
    }

    /// <summary>
    /// Performs the poll submission operation for Judge0Client.
    /// </summary>
    private async Task<Judge0SubmissionResult> PollSubmissionAsync(
        HttpClient httpClient,
        string token,
        bool visibleOutput,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < Math.Max(1, _options.MaxPollAttempts); attempt++)
        {
            var result = await httpClient.GetFromJsonAsync<Judge0SubmissionResult>(
                $"submissions/{Uri.EscapeDataString(token)}?base64_encoded=false&fields=token,status,time,memory,compile_output,stderr,message{(visibleOutput ? ",stdout" : "")}",
                JsonOptions,
                cancellationToken);

            if (result == null)
            {
                throw new InvalidOperationException("Judge0 returned an empty submission result.");
            }

            result.Token = string.IsNullOrWhiteSpace(result.Token) ? token : result.Token;
            if (result.Status?.Id is not (1 or 2))
            {
                return result;
            }

            await Task.Delay(
                Math.Max(100, _options.PollIntervalMilliseconds),
                cancellationToken);
        }

        return new Judge0SubmissionResult
        {
            Token = token,
            Status = new Judge0Status(0, "Polling Timeout"),
            Message = "Judge0 did not finish before the configured polling limit."
        };
    }

    /// <summary>
    /// Performs the try get language id operation for Judge0Client.
    /// </summary>
    private bool TryGetLanguageId(string language, out int languageId)
    {
        if (_options.LanguageIds.TryGetValue(language, out languageId))
        {
            return true;
        }

        var normalized = language.Trim().ToLowerInvariant();
        return _options.LanguageIds.TryGetValue(normalized, out languageId);
    }

    /// <summary>
    /// Executes local for Judge0Client.
    /// </summary>
    private static CodingSubmissionDto ExecuteLocal(
        CreateSubmissionRequestDto request,
        IReadOnlyList<CodingTestCaseDto> testCases)
    {
        return new CodingSubmissionDto
        {
            Language = request.Language,
            Status = "Judge Unavailable",
            Error = "Code execution is unavailable. No tests were run and no progress was awarded.",
            PassedTests = 0,
            TotalTests = testCases.Count
        };
    }
    private sealed record Judge0SubmissionRequest(
        [property: JsonPropertyName("source_code")] string SourceCode,
        [property: JsonPropertyName("language_id")] int LanguageId,
        [property: JsonPropertyName("stdin")] string Stdin,
        [property: JsonPropertyName("expected_output")] string? ExpectedOutput,
        [property: JsonPropertyName("cpu_time_limit")] double CpuTimeLimit,
        [property: JsonPropertyName("wall_time_limit")] double WallTimeLimit,
        [property: JsonPropertyName("memory_limit")] int MemoryLimit,
        [property: JsonPropertyName("enable_network")] bool EnableNetwork = false,
        [property: JsonPropertyName("max_processes_and_or_threads")] int MaxProcesses = 64,
        [property: JsonPropertyName("max_file_size")] int MaxFileSize = 64);

    private sealed record Judge0CreatedSubmission(
        [property: JsonPropertyName("token")] string Token);

    private sealed class Judge0SubmissionResult
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        public Judge0Status? Status { get; set; }

        [JsonPropertyName("stdout")]
        public string? Stdout { get; set; }

        [JsonPropertyName("stderr")]
        public string? Stderr { get; set; }

        [JsonPropertyName("compile_output")]
        public string? CompileOutput { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("time")]
        public string? Time { get; set; }

        [JsonPropertyName("memory")]
        public int? Memory { get; set; }
    }

    private sealed record Judge0Status(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("description")] string Description);
}
