using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IAxiPassportAnalyticsService
{
    Task<AxiPassportAnalyticsDto?> GetByCandidateIdAsync(
        Guid candidateId,
        bool refresh,
        CancellationToken cancellationToken = default);

    Task<AxiPassportAnalyticsDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        bool refresh,
        CancellationToken cancellationToken = default);
}
