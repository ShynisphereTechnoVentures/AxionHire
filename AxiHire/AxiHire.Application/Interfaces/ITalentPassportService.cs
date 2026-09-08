using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface ITalentPassportService
{
    /// <summary>
    /// Adds evidence for ITalentPassportService.
    /// </summary>
    Task<TalentEvidenceDto?> AddEvidenceAsync(Guid candidateId, SaveTalentEvidenceRequestDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Deletes evidence for ITalentPassportService.
    /// </summary>
    Task<bool> DeleteEvidenceAsync(Guid candidateId, Guid evidenceId, CancellationToken cancellationToken = default);
    /// <summary>
    /// Calculates role fit for ITalentPassportService.
    /// </summary>
    Task<RoleFitDto?> CalculateRoleFitAsync(Guid jobId, RoleFitRequestDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Compares candidates for ITalentPassportService.
    /// </summary>
    Task<List<RoleFitDto>> CompareCandidatesAsync(Guid jobId, CandidateComparisonRequestDto request, CancellationToken cancellationToken = default);
}
