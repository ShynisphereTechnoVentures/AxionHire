using AxiPlus.API.Seed;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public class AxiPlusCurriculumTimetableSeederTests
{
    [Fact]
    public async Task Curriculum_schedule_replaces_legacy_demo_and_is_idempotent()
    {
        await using var context = CreateContext();
        var batch = AddFoundationBatch(context);
        context.BatchTimetableEntries.AddRange(
            LegacyEntry(batch, DayOfWeek.Monday, "HTML & Semantic Structure"),
            LegacyEntry(batch, DayOfWeek.Tuesday, "CSS Layout & Responsive Design"),
            LegacyEntry(batch, DayOfWeek.Wednesday, "JavaScript Fundamentals"),
            LegacyEntry(batch, DayOfWeek.Thursday, "Guided Practice Lab"),
            LegacyEntry(batch, DayOfWeek.Friday, "Weekly Assignment Review"));
        await context.SaveChangesAsync();

        await AxiPlusCurriculumTimetableSeeder.SeedAsync(context);
        await AxiPlusCurriculumTimetableSeeder.SeedAsync(context);

        var entries = await context.BatchTimetableEntries
            .Where(x => x.BatchId == batch.Id)
            .ToListAsync();

        Assert.Equal(9, entries.Count);
        Assert.Equal(3, entries.Count(x => x.ActivityType == TimetableActivityType.Class));
        Assert.Equal(5, entries.Count(x => x.ActivityType == TimetableActivityType.Practice));
        Assert.Single(entries, x => x.ActivityType == TimetableActivityType.Assignment);
        Assert.All(entries, x => Assert.False(string.IsNullOrWhiteSpace(x.Purpose)));
        Assert.DoesNotContain(entries, x => x.Title == "HTML & Semantic Structure");
    }

    [Fact]
    public async Task Curriculum_schedule_preserves_an_admin_customized_timetable()
    {
        await using var context = CreateContext();
        var batch = AddFoundationBatch(context);
        context.BatchTimetableEntries.Add(LegacyEntry(
            batch,
            DayOfWeek.Sunday,
            "Custom Administrator Session"));
        await context.SaveChangesAsync();

        await AxiPlusCurriculumTimetableSeeder.SeedAsync(context);

        var entry = await context.BatchTimetableEntries.SingleAsync();
        Assert.Equal("Custom Administrator Session", entry.Title);
    }

    /// <summary>
    /// Adds the exact foundation track targeted by the curriculum seeder.
    /// </summary>
    private static Batch AddFoundationBatch(AppDbContext context)
    {
        var track = new Track
        {
            Id = 1,
            Name = "Professional & Digital Foundations",
            Level = "Foundation",
            BatchPrefix = "FDN-",
            IsActive = true
        };
        var batch = new Batch
        {
            Id = Guid.NewGuid(),
            Name = "AXF-REG-001",
            BatchNumber = 1,
            Track = track,
            TrackId = track.Id,
            Level = track.Level
        };
        context.AddRange(track, batch);
        return batch;
    }

    /// <summary>
    /// Creates one replaceable demo row used to verify migration behavior.
    /// </summary>
    private static BatchTimetableEntry LegacyEntry(
        Batch batch,
        DayOfWeek day,
        string title) => new()
    {
        Batch = batch,
        BatchId = batch.Id,
        DayOfWeek = day,
        StartTime = new TimeOnly(9, 0),
        EndTime = new TimeOnly(10, 0),
        Title = title
    };

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
