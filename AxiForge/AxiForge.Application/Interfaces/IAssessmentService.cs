using AxiForge.Application.DTOs.Assessments;

namespace AxiForge.Application.Interfaces;

public interface IAssessmentService
{
    /// <summary>
    /// Retrieves templates for IAssessmentService.
    /// </summary>
    Task<List<AssessmentTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves template for IAssessmentService.
    /// </summary>
    Task<AssessmentDetailDto?> GetTemplateAsync(Guid assessmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Starts data for IAssessmentService.
    /// </summary>
    Task<AssessmentSessionDto> StartAsync(Guid accountId, Guid assessmentId, CancellationToken cancellationToken);

    /// <summary>
    /// Submits data for IAssessmentService.
    /// </summary>
    Task<AssessmentResultDto> SubmitAsync(Guid accountId, SubmitAssessmentRequestDto request, CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves my results for IAssessmentService.
    /// </summary>
    Task<List<AssessmentResultDto>> GetMyResultsAsync(Guid accountId, CancellationToken cancellationToken);
}
