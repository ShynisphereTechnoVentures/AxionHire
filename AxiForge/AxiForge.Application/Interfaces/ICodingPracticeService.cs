using AxiForge.Application.DTOs.Coding;

namespace AxiForge.Application.Interfaces;

public interface ICodingPracticeService
{
    Task<CodingSubmissionDto?> GetSubmissionAsync(Guid accountId, Guid submissionId, CancellationToken cancellationToken);
    /// <summary>
    /// Retrieves problems for ICodingPracticeService.
    /// </summary>
    Task<List<CodingProblemSummaryDto>> GetProblemsAsync(
        string? topic,
        string? difficulty,
        string? search,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves problem for ICodingPracticeService.
    /// </summary>
    Task<CodingProblemDetailDto?> GetProblemAsync(Guid problemId, CancellationToken cancellationToken);

    /// <summary>
    /// Submits data for ICodingPracticeService.
    /// </summary>
    Task<CodingSubmissionDto> SubmitAsync(
        Guid accountId,
        CreateSubmissionRequestDto request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves my submissions for ICodingPracticeService.
    /// </summary>
    Task<List<CodingSubmissionDto>> GetMySubmissionsAsync(
        Guid accountId,
        CancellationToken cancellationToken, Guid? problemId = null);
}
