using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IAxiPassportAnalyticsService
{
    /// <summary>
    /// Retrieves by candidate id for IAxiPassportAnalyticsService.
    /// </summary>
    Task<AxiPassportAnalyticsDto?> GetByCandidateIdAsync(
        Guid candidateId,
        bool refresh,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves by axi core user id for IAxiPassportAnalyticsService.
    /// </summary>
    Task<AxiPassportAnalyticsDto?> GetByAxiCoreUserIdAsync(
        Guid axiCoreUserId,
        bool refresh,
        CancellationToken cancellationToken = default);
}
