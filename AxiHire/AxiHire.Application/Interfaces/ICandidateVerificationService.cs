using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface ICandidateVerificationService
{
    Task<List<CandidateSummaryDto>> GetCandidatesAsync(
        CancellationToken cancellationToken = default);

    Task<CandidateDetailDto?> GetCandidateAsync(
        Guid candidateId,
        CancellationToken cancellationToken = default);

    Task<CandidateInviteDto?> CreateInviteAsync(
        Guid candidateId,
        CreateCandidateInviteRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CandidateNoteDto?> AddNoteAsync(
        Guid candidateId,
        SaveCandidateNoteRequestDto request,
        CancellationToken cancellationToken = default);

    Task<bool> SetShortlistAsync(
        Guid candidateId,
        ShortlistCandidateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CandidateDetailDto?> VerifyCandidateAccessAsync(
        string verificationCode,
        CancellationToken cancellationToken = default);
}
