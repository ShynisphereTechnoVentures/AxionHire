using AxiForge.Infrastructure.Options;
using AxiForge.Infrastructure.Services;
using Microsoft.Extensions.Options;

namespace AxiForge.API.Workers;

public sealed class SubmissionWorker(IServiceScopeFactory scopes, IOptions<SubmissionQueueOptions> options,
    ILogger<SubmissionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                if (await scope.ServiceProvider.GetRequiredService<SubmissionProcessor>().ProcessNextAsync(stoppingToken)) continue;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                // Avoid recording provider response bodies, source code or credentials in logs.
                logger.LogWarning("Submission worker failed ({ErrorType}); persisted jobs remain recoverable.", ex.GetType().Name);
            }
            try { await Task.Delay(Math.Clamp(options.Value.PollMilliseconds, 250, 30_000), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
