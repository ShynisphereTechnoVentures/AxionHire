using System.Text.Json;
using AxiCore.Diagnostics;
using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using AxiForge.Domain.Entities;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AxiForge.Infrastructure.Services;

public sealed class CodingPracticeService : ICodingPracticeService
{
    private readonly AxiForgeDbContext _context;
    private readonly AxiForge.Infrastructure.Options.Judge0Options _judgeOptions;
    private readonly ILogger<CodingPracticeService> _logger;

    /// <summary>
    /// Initializes a new instance of CodingPracticeService.
    /// </summary>
    public CodingPracticeService(
        AxiForgeDbContext context,
        Microsoft.Extensions.Options.IOptions<AxiForge.Infrastructure.Options.Judge0Options> judgeOptions,
        ILogger<CodingPracticeService> logger)
    {
        _context = context;
        _judgeOptions = judgeOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Gets the published coding problem bank.
    /// Returns summary rows so the practice list can render quickly.
    /// </summary>
    public async Task<List<CodingProblemSummaryDto>> GetProblemsAsync(
        string? topic,
        string? difficulty,
        string? search,
        CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CodingPracticeService), nameof(GetProblemsAsync));
        try
        {
            var query = _context.CodingProblems
                .Where(x => x.IsPublished);

            if (!string.IsNullOrWhiteSpace(topic))
            {
                query = query.Where(x => x.Topic == topic || x.Tags.Contains(topic));
            }

            if (!string.IsNullOrWhiteSpace(difficulty))
            {
                query = query.Where(x => x.Difficulty == difficulty);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Title.Contains(search) ||
                    x.Description.Contains(search) ||
                    x.Topic.Contains(search) ||
                    x.Tags.Contains(search));
            }

            return await query
                .OrderBy(x => x.Topic)
                .ThenBy(x => x.Title)
                .Select(x => new CodingProblemSummaryDto
                {
                    Id = x.Id,
                    Slug = x.Slug,
                    Title = x.Title,
                    Difficulty = x.Difficulty,
                    Topic = x.Topic,
                    Tags = x.Tags,
                    ClassTags = x.ClassTags,
                    CompanyTags = x.CompanyTags
                })
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Gets one coding problem with visible sample test cases.
    /// Returns problem details so the editor can render instructions and starter code.
    /// </summary>
    public async Task<CodingProblemDetailDto?> GetProblemAsync(
        Guid problemId,
        CancellationToken cancellationToken)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CodingPracticeService), nameof(GetProblemAsync));
        try
        {
            var problem = await _context.CodingProblems
                .Include(x => x.TestCases)
                .FirstOrDefaultAsync(x => x.Id == problemId && x.IsPublished, cancellationToken);

            return problem == null ? null : ToDetail(problem);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>Persist tests and source before returning; a worker executes the immutable snapshot.</summary>
    public async Task<CodingSubmissionDto> SubmitAsync(Guid accountId, CreateSubmissionRequestDto request, CancellationToken ct)
    {
        if (request.ProblemId == Guid.Empty || string.IsNullOrWhiteSpace(request.SourceCode) ||
            System.Text.Encoding.UTF8.GetByteCount(request.SourceCode) > 100_000)
            throw new ArgumentException("Choose a problem and provide source code of at most 100 KB.");
        var language = (request.Language ?? "").Trim().ToLowerInvariant();
        if (!_judgeOptions.LanguageIds.ContainsKey(language)) throw new ArgumentException("The selected language is not supported.");
        if (request.RequestId == Guid.Empty) throw new ArgumentException("Request ID cannot be empty.");
        if (request.CustomInput != null && (!request.UseSampleOnly || System.Text.Encoding.UTF8.GetByteCount(request.CustomInput) > 10_000))
            throw new ArgumentException("Custom input is limited to 10 KB and is only allowed for practice runs.");
        await using var transaction = await SubmissionPersistence.BeginForAccountAsync(_context, accountId, ct);
        if (request.RequestId.HasValue)
        {
            var previous = await _context.CodingSubmissions.Include(x => x.Problem)
                .SingleOrDefaultAsync(x => x.AccountId == accountId && x.RequestId == request.RequestId, ct);
            if (previous != null)
            {
                if (previous.ProblemId != request.ProblemId || previous.SourceCode != request.SourceCode ||
                    previous.Language != language || previous.UseSampleOnly != request.UseSampleOnly || previous.CustomInput != request.CustomInput)
                    throw new SubmissionConflictException("This request ID has already been used for different code.");
                return SubmissionPersistence.ToDto(previous, previous.Problem.Title);
            }
        }
        if (await _context.CodingSubmissions.CountAsync(x => x.AccountId == accountId &&
            (x.Status == "Queued" || x.Status == "Running"), ct) >= 5)
            throw new SubmissionConflictException("You already have five pending submissions. Wait for a result.");
        var problem = await _context.CodingProblems.Include(x => x.TestCases)
            .SingleOrDefaultAsync(x => x.Id == request.ProblemId && x.IsPublished, ct)
            ?? throw new KeyNotFoundException("Published problem not found.");
        var cases = problem.TestCases.Where(x => !request.UseSampleOnly || !x.IsHidden)
            .OrderBy(x => x.Order).ThenBy(x => x.Id)
            .Select(x => new CodingTestCaseDto { Input = x.Input, ExpectedOutput = x.ExpectedOutput }).ToList();
        if (request.CustomInput != null) cases = [new CodingTestCaseDto { Input = request.CustomInput, ExpectedOutput = "" }];
        if (cases.Count == 0 || cases.Count > 100 || (!request.UseSampleOnly && !problem.TestCases.Any(x => x.IsHidden)))
            throw new SubmissionConflictException("This problem does not have a complete executable test suite. Contact your mentor.");
        var snapshot = JsonSerializer.Serialize(cases);
        var submission = new CodingSubmission
        {
            AccountId = accountId, ProblemId = problem.Id, Language = language, SourceCode = request.SourceCode,
            RequestId = request.RequestId, UseSampleOnly = request.UseSampleOnly, CustomInput = request.CustomInput, Status = "Queued",
            TotalTests = cases.Count, TestSnapshotJson = snapshot,
            TestSnapshotHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(snapshot))),
            TimeLimitMilliseconds = Math.Clamp(problem.TimeLimitMilliseconds, 100, 10_000),
            MemoryLimitKb = Math.Clamp(problem.MemoryLimitKb, 16_384, 524_288),
            AvailableAt = DateTime.UtcNow, SubmittedAt = DateTime.UtcNow
        };
        _context.CodingSubmissions.Add(submission);
        await _context.SaveChangesAsync(ct);
        if (transaction != null) await transaction.CommitAsync(ct);
        return SubmissionPersistence.ToDto(submission, problem.Title);
    }

    public async Task<CodingSubmissionDto?> GetSubmissionAsync(Guid accountId, Guid submissionId, CancellationToken ct)
    {
        var row = await _context.CodingSubmissions.AsNoTracking().Include(x => x.Problem)
            .SingleOrDefaultAsync(x => x.Id == submissionId && x.AccountId == accountId, ct);
        if (row == null) return null;
        var result = SubmissionPersistence.ToDto(row, row.Problem.Title);
        result.SourceCode = row.SourceCode; // Only this owner-checked detail endpoint returns source.
        return result;
    }

    /// <summary>
    /// Retrieves my submissions for CodingPracticeService.
    /// </summary>
    public async Task<List<CodingSubmissionDto>> GetMySubmissionsAsync(
        Guid accountId,
        CancellationToken cancellationToken, Guid? problemId = null)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(CodingPracticeService), nameof(GetMySubmissionsAsync));
        try
        {
            return await _context.CodingSubmissions
                .Include(x => x.Problem)
                .Where(x => x.AccountId == accountId && (!problemId.HasValue || x.ProblemId == problemId.Value))
                .OrderByDescending(x => x.SubmittedAt)
                .Take(25)
                .Select(x => new CodingSubmissionDto
                {
                    Id = x.Id,
                    ProblemId = x.ProblemId,
                    ProblemTitle = x.Problem.Title,
                    Language = x.Language,
                    LanguageId = x.LanguageId,
                    Status = x.Status,
                    Output = x.Output,
                    Error = x.Error,
                    RuntimeMilliseconds = x.RuntimeMilliseconds,
                    MemoryKb = x.MemoryKb,
                    PassedTests = x.PassedTests,
                    TotalTests = x.TotalTests,
                    SubmittedAt = x.SubmittedAt, CompletedAt = x.CompletedAt, UseSampleOnly = x.UseSampleOnly, IsCustomRun = x.CustomInput != null
                })
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Maps a coding problem entity to details.
    /// Returns a DTO because API clients should not depend on EF entities.
    /// </summary>
    private static CodingProblemDetailDto ToDetail(CodingProblem problem)
    {
        Console.WriteLine("Entering -> CodingPracticeService.cs -> ToDetail");
        try
        {
            return new CodingProblemDetailDto
            {
                Id = problem.Id,
                Slug = problem.Slug,
                Title = problem.Title,
                Difficulty = problem.Difficulty,
                Topic = problem.Topic,
                Tags = problem.Tags,
                ClassTags = problem.ClassTags,
                CompanyTags = problem.CompanyTags,
                Description = problem.Description,
                InputFormat = problem.InputFormat,
                OutputFormat = problem.OutputFormat,
                Constraints = problem.Constraints,
                Examples = problem.Examples,
                Explanation = problem.Explanation,
                Hints = JsonSerializer.Deserialize<List<string>>(problem.HintsJson) ?? new(),
                StarterCode = problem.StarterCode,
                StarterCodeByLanguage = ParseStarterCodeByLanguage(problem.StarterCodeByLanguage, problem.StarterCode),
                TimeLimitMilliseconds = problem.TimeLimitMilliseconds,
                MemoryLimitKb = problem.MemoryLimitKb,
                SampleTestCases = problem.TestCases
                    .Where(x => !x.IsHidden)
                    .OrderBy(x => x.Order)
                    .Select(x => new CodingTestCaseDto
                    {
                        Input = x.Input,
                        ExpectedOutput = x.ExpectedOutput
                    })
                    .ToList()
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> CodingPracticeService.cs -> ToDetail -> {ex.Message}");
            throw;
        }
        finally
        {
            Console.WriteLine("Exiting -> CodingPracticeService.cs -> ToDetail");
        }
    }

    /// <summary>
    /// Parses language-specific starter code from JSON.
    /// Returns a dictionary with a fallback local entry so the editor always has starter code.
    /// </summary>
    private static Dictionary<string, string> ParseStarterCodeByLanguage(string json, string fallbackStarterCode)
    {
        Console.WriteLine("Entering -> CodingPracticeService.cs -> ParseStarterCodeByLanguage");
        try
        {
            if (!string.IsNullOrWhiteSpace(json))
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (parsed != null && parsed.Count > 0)
                {
                    return parsed;
                }
            }

            return new Dictionary<string, string>
            {
                ["local"] = fallbackStarterCode,
                ["csharp"] = fallbackStarterCode
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception -> CodingPracticeService.cs -> ParseStarterCodeByLanguage -> {ex.Message}");
            return new Dictionary<string, string>
            {
                ["local"] = fallbackStarterCode,
                ["csharp"] = fallbackStarterCode
            };
        }
        finally
        {
            Console.WriteLine("Exiting -> CodingPracticeService.cs -> ParseStarterCodeByLanguage");
        }
    }

}
