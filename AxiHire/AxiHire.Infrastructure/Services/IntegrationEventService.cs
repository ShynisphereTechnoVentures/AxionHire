using System.Text.Json;
using AxiHire.Application.DTOs;
using AxiHire.Application.Interfaces;
using AxiHire.Domain.Entities;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiHire.Infrastructure.Services;

public sealed class IntegrationEventService(AxiHireDbContext context) : IIntegrationEventService
{
    /// <summary>
    /// Queues data for IntegrationEventService.
    /// </summary>
    public async Task<Guid> EnqueueAsync(
        QueueIntegrationEventRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.AxiCoreUserId == Guid.Empty)
        {
            throw new ArgumentException("AxiCore user ID is required.", nameof(request));
        }

        var eventType = string.IsNullOrWhiteSpace(request.EventType)
            ? "PassportSignalsChanged"
            : request.EventType.Trim();
        var key = string.IsNullOrWhiteSpace(request.DeduplicationKey)
            ? $"{eventType}:{request.AxiCoreUserId}:{DateTime.UtcNow:yyyyMMddHHmm}"
            : request.DeduplicationKey.Trim();

        var existing = await context.IntegrationEvents
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.DeduplicationKey == key, cancellationToken);
        if (existing != null)
        {
            return existing.Id;
        }

        var record = new IntegrationEventRecord
        {
            EventType = eventType,
            SubjectId = request.AxiCoreUserId,
            DeduplicationKey = key,
            PayloadJson = JsonSerializer.Serialize(new
            {
                request.SourceProduct,
                request.Data
            }),
            OccurredAt = DateTime.UtcNow,
            NextAttemptAt = DateTime.UtcNow
        };
        context.IntegrationEvents.Add(record);
        await context.SaveChangesAsync(cancellationToken);
        return record.Id;
    }

    /// <summary>
    /// Queues passport refresh for IntegrationEventService.
    /// </summary>
    public Task<Guid> EnqueuePassportRefreshAsync(
        Guid axiCoreUserId,
        string reason,
        CancellationToken cancellationToken = default) =>
        EnqueueAsync(new QueueIntegrationEventRequestDto
        {
            EventType = "PassportSignalsChanged",
            AxiCoreUserId = axiCoreUserId,
            SourceProduct = "AxiHire",
            DeduplicationKey = $"passport:{axiCoreUserId}:{DateTime.UtcNow:yyyyMMddHHmmss}",
            Data = new Dictionary<string, string> { ["reason"] = reason }
        }, cancellationToken);

    /// <summary>
    /// Retrieves recent for IntegrationEventService.
    /// </summary>
    public async Task<List<IntegrationEventStatusDto>> GetRecentAsync(
        int take,
        CancellationToken cancellationToken = default) =>
        await context.IntegrationEvents
            .AsNoTracking()
            .OrderByDescending(x => x.OccurredAt)
            .Take(Math.Clamp(take, 1, 100))
            .Select(x => new IntegrationEventStatusDto
            {
                Id = x.Id,
                EventType = x.EventType,
                SubjectId = x.SubjectId,
                Status = x.Status,
                Attempts = x.Attempts,
                OccurredAt = x.OccurredAt,
                ProcessedAt = x.ProcessedAt,
                LastError = x.LastError
            })
            .ToListAsync(cancellationToken);
}
