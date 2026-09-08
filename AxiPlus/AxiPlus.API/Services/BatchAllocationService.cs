using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using AxiCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

public class BatchAllocationService
{
    private readonly AppDbContext _context;
    private readonly ILogger<BatchAllocationService> _logger;

    /// <summary>
    /// Initializes a new instance of BatchAllocationService.
    /// </summary>
    public BatchAllocationService(
        AppDbContext context,
        ILogger<BatchAllocationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Allocates a student to an available batch for the selected track.
    /// Creates the next batch only when every active batch for that track is full.
    /// </summary>
    public async Task<Batch> AllocateBatchAsync(Track track)
    {
        return (await AllocateBatchWithDetailsAsync(track)).Batch;
    }

    /// <summary>
    /// Performs the allocate batch with details operation for BatchAllocationService.
    /// </summary>
    public async Task<BatchAllocationResult> AllocateBatchWithDetailsAsync(Track track)
    {
        using var trace = FunctionTrace.Enter(
            _logger,
            nameof(BatchAllocationService),
            nameof(AllocateBatchWithDetailsAsync));

        try
        {
            var batch = await _context.Batches
                .Where(x =>
                    x.TrackId == track.Id &&
                    x.IsActive &&
                    x.CurrentStrength < x.Capacity)
                .OrderBy(x => x.BatchNumber)
                .FirstOrDefaultAsync();

            if (batch != null)
            {
                batch.CurrentStrength++;

                await _context.SaveChangesAsync();

                return new BatchAllocationResult(batch, false, false);
            }

            var existingActiveBatchCount = await _context.Batches
                .CountAsync(x => x.TrackId == track.Id && x.IsActive);

            var lastBatchNumber = await _context.Batches
                .Where(x => x.TrackId == track.Id)
                .MaxAsync(x => (int?)x.BatchNumber) ?? 0;
            var nextBatchNumber = lastBatchNumber + 1;

            var newBatch = new Batch
            {
                Id = Guid.NewGuid(),
                TrackId = track.Id,
                BatchNumber = nextBatchNumber,
                Name = $"{track.BatchPrefix}{nextBatchNumber}",
                Level = track.Level,
                Capacity = 15,
                CurrentStrength = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Batches.Add(newBatch);
            _context.AdminNotifications.Add(new AdminNotification
            {
                Title = "Automatic batch created",
                Message = existingActiveBatchCount > 0
                    ? $"{newBatch.Name} was created automatically for {track.Name} because all active batches reached capacity. Assign mentors and publish its timetable."
                    : $"{newBatch.Name} was created automatically for {track.Name} because no active batch had capacity. Assign mentors and publish its timetable.",
                Type = "BatchCreated",
                RelatedBatch = newBatch
            });


            await _context.SaveChangesAsync();

            return new BatchAllocationResult(
                newBatch,
                true,
                existingActiveBatchCount > 0);
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }
}

public sealed record BatchAllocationResult(
    Batch Batch,
    bool CreatedBatch,
    bool CreatedAfterCapacityRollover);
