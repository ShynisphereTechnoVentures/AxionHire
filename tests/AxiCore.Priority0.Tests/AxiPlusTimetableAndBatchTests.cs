using AxiPlus.API.Services;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using AxiPlus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AxiCore.Priority0.Tests;

public class AxiPlusTimetableAndBatchTests
{
    [Fact]
    public async Task Automatic_batch_creation_persists_an_admin_notification()
    {
        await using var context = CreateContext();
        var track = new Track
        {
            Id = 1,
            Name = "Foundation",
            Level = "Foundation",
            BatchPrefix = "FND-",
            IsActive = true
        };
        context.Tracks.Add(track);
        await context.SaveChangesAsync();

        var service = new BatchAllocationService(
            context,
            NullLogger<BatchAllocationService>.Instance);

        var result = await service.AllocateBatchWithDetailsAsync(track);

        Assert.True(result.CreatedBatch);
        Assert.Equal("FND-1", result.Batch.Name);
        var notification = await context.AdminNotifications.SingleAsync();
        Assert.Equal("BatchCreated", notification.Type);
        Assert.Equal(result.Batch.Id, notification.RelatedBatchId);
        Assert.False(notification.IsRead);
    }

    [Fact]
    public async Task Student_timetable_returns_only_the_assigned_batch_schedule()
    {
        await using var context = CreateContext();
        var track = new Track
        {
            Id = 1,
            Name = "Foundation",
            Level = "Foundation",
            BatchPrefix = "FND-",
            IsActive = true
        };
        var assignedBatch = new Batch
        {
            Id = Guid.NewGuid(),
            Name = "FND-1",
            BatchNumber = 1,
            Track = track,
            TrackId = track.Id,
            Level = track.Level
        };
        var otherBatch = new Batch
        {
            Id = Guid.NewGuid(),
            Name = "FND-2",
            BatchNumber = 2,
            Track = track,
            TrackId = track.Id,
            Level = track.Level
        };
        var student = new Student
        {
            Id = Guid.NewGuid(),
            Email = "student@example.com",
            FullName = "Student One",
            Track = track,
            TrackId = track.Id,
            BatchId = assignedBatch.Id
        };

        context.AddRange(track, assignedBatch, otherBatch, student);
        context.BatchTimetableEntries.AddRange(
            new BatchTimetableEntry
            {
                Batch = assignedBatch,
                BatchId = assignedBatch.Id,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(10, 0),
                Title = "HTML Fundamentals"
            },
            new BatchTimetableEntry
            {
                Batch = otherBatch,
                BatchId = otherBatch.Id,
                DayOfWeek = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(11, 0),
                EndTime = new TimeOnly(12, 0),
                Title = "Other Batch Session"
            });
        await context.SaveChangesAsync();

        var service = new StudentPortalService(context);
        var timetable = await service.GetTimetableAsync(student.Email);

        var entry = Assert.Single(timetable);
        Assert.Equal("HTML Fundamentals", entry.Title);
        Assert.Equal(assignedBatch.Id, entry.BatchId);
    }

    /// <summary>
    /// Creates an isolated in-memory AxiPlus database for each feature test.
    /// </summary>
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}

