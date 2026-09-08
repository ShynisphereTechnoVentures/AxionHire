using AxiForge.Application.DTOs.Coding;

namespace AxiForge.Application.Interfaces;

public interface IJudge0Client
{
    /// <summary>
    /// Executes data for IJudge0Client.
    /// </summary>
    Task<CodingSubmissionDto> ExecuteAsync(
        CreateSubmissionRequestDto request,
        IReadOnlyList<CodingTestCaseDto> testCases,
        CancellationToken cancellationToken);
}
