using AxiForge.Application.DTOs.Coding;
using AxiForge.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace AxiForge.Infrastructure.Services;

// Retained for compatibility with development registrations; this is not an execution engine.
public sealed class LocalJudge0Client(ILogger<LocalJudge0Client> logger) : IJudge0Client
{
    public Task<CodingSubmissionDto> ExecuteAsync(CreateSubmissionRequestDto request,
        IReadOnlyList<CodingTestCaseDto> testCases, CancellationToken cancellationToken)
    {
        logger.LogWarning("Submission was not graded because no execution engine is configured.");
        return Task.FromResult(new CodingSubmissionDto
        {
            Language = request.Language,
            Status = "Judge Unavailable",
            Error = "Code execution is unavailable. No tests were run and no progress was awarded.",
            PassedTests = 0,
            TotalTests = testCases.Count
        });
    }
}