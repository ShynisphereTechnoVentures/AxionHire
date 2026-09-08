using AxiHire.Application.DTOs;

namespace AxiHire.Application.Interfaces;

public interface IIntegrationEventService
{
    /// <summary>
    /// Queues data for IIntegrationEventService.
    /// </summary>
    Task<Guid> EnqueueAsync(QueueIntegrationEventRequestDto request, CancellationToken cancellationToken = default);
    /// <summary>
    /// Queues passport refresh for IIntegrationEventService.
    /// </summary>
    Task<Guid> EnqueuePassportRefreshAsync(Guid axiCoreUserId, string reason, CancellationToken cancellationToken = default);
    /// <summary>
    /// Retrieves recent for IIntegrationEventService.
    /// </summary>
    Task<List<IntegrationEventStatusDto>> GetRecentAsync(int take, CancellationToken cancellationToken = default);
}
