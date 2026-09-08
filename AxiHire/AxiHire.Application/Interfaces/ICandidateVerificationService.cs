using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface ICandidateVerificationService
{
    /// <summary>
    /// Retrieves candidates for ICandidateVerificationService.
    /// </summary>
    Task<List<CandidateSummaryDto>> GetCandidatesAsync(
        Guid recruiterOrganizationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves candidate for ICandidateVerificationService.
    /// </summary>
    Task<CandidateDetailDto?> GetCandidateAsync(
        Guid candidateId,
        Guid? recruiterOrganizationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates invite for ICandidateVerificationService.
    /// </summary>
    Task<CandidateInviteDto?> CreateInviteAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        CreateCandidateInviteRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds note for ICandidateVerificationService.
    /// </summary>
    Task<CandidateNoteDto?> AddNoteAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        SaveCandidateNoteRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets shortlist for ICandidateVerificationService.
    /// </summary>
    Task<bool> SetShortlistAsync(
        Guid candidateId,
        Guid recruiterOrganizationId,
        ShortlistCandidateRequestDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies candidate access for ICandidateVerificationService.
    /// </summary>
    Task<CandidateDetailDto?> VerifyCandidateAccessAsync(
        string verificationCode,
        CancellationToken cancellationToken = default);
}
