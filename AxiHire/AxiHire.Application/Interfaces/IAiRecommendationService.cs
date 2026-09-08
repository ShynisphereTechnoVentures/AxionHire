using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IAiRecommendationService
{
    /// <summary>
    /// Retrieves data for IAiRecommendationService.
    /// </summary>
    Task<AiRecommendationDto?> GetAsync(Guid axiCoreUserId, bool refresh, CancellationToken cancellationToken = default);
}
