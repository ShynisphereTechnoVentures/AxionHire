using AxiHire.Application.Interfaces;
using AxiHire.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AxiHire.Infrastructure.Workers;

public sealed class PassportSynchronizationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PassportSynchronizationWorker> logger) : BackgroundService
{
    private DateTime _nextFullSweepAt = DateTime.MinValue;
    /// <summary>
    /// Executes data for PassportSynchronizationWorker.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Passport synchronization worker batch failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    /// <summary>
    /// Processes batch for PassportSynchronizationWorker.
    /// </summary>
    private async Task ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AxiHireDbContext>();
        var now = DateTime.UtcNow;
        var events = await context.IntegrationEvents
            .Where(x => (x.Status == "Pending" || x.Status == "Retry") &&
                x.NextAttemptAt <= now && x.Attempts < 5)
            .OrderBy(x => x.OccurredAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (events.Count == 0 && now >= _nextFullSweepAt)
        {
            var publisher = scope.ServiceProvider.GetRequiredService<AxiHire.Infrastructure.Services.AutomatedEvidencePublisher>();
            var userIds = await context.CandidatePassportSnapshots.AsNoTracking().Select(x => x.AxiCoreUserId).ToListAsync(cancellationToken);
            foreach (var userId in userIds) await publisher.PublishAsync(userId, cancellationToken);
            _nextFullSweepAt = now.AddHours(1);
        }
        foreach (var item in events)
        {
            item.Status = "Processing";
            item.Attempts++;
            await context.SaveChangesAsync(cancellationToken);
            try
            {
                var publisher = scope.ServiceProvider.GetRequiredService<AxiHire.Infrastructure.Services.AutomatedEvidencePublisher>();
                var analytics = scope.ServiceProvider.GetRequiredService<IAxiPassportAnalyticsService>();
                var recommendation = scope.ServiceProvider.GetRequiredService<IAiRecommendationService>();
                await publisher.PublishAsync(item.SubjectId, cancellationToken);
                await analytics.GetByAxiCoreUserIdAsync(item.SubjectId, true, cancellationToken);
                await recommendation.GetAsync(item.SubjectId, true, cancellationToken);
                item.Status = "Completed";
                item.ProcessedAt = DateTime.UtcNow;
                item.LastError = string.Empty;
            }
            catch (Exception ex)
            {
                item.Status = item.Attempts >= 5 ? "Failed" : "Retry";
                item.NextAttemptAt = DateTime.UtcNow.AddSeconds(Math.Pow(2, item.Attempts) * 10);
                item.LastError = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
                logger.LogWarning(ex, "Integration event {EventId} failed on attempt {Attempt}.", item.Id, item.Attempts);
            }
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
