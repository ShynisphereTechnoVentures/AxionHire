using AxiPlus.API.Seed;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public class AxiPlusCurriculumSeederTests
{
    private static readonly string[] FullStackTrackNames =
    [
        "Professional & Digital Foundations",
        "Frontend Web Engineering",
        "Backend, Data & Cloud Engineering",
        "Career Readiness, Capstone & Placement"
    ];

    [Fact]
    public async Task Seeder_applies_complete_curriculum_and_reuses_existing_foundation_track()
    {
        await using var context = CreateContext();
        var legacyTrack = new Track
        {
            Id = 1,
            Name = "Foundation",
            Level = "Foundation",
            Priority = 0,
            BatchPrefix = "FDN-",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var legacyModule = new Module
        {
            Id = 1,
            Title = "Orientation",
            Description = "Legacy foundation module.",
            IsPublished = true,
            IsActive = true,
            Order = 1,
            CreatedAt = DateTime.UtcNow
        };
        var batch = new Batch
        {
            Id = Guid.NewGuid(),
            Name = "FDN-1",
            BatchNumber = 1,
            Track = legacyTrack,
            TrackId = legacyTrack.Id,
            Level = legacyTrack.Level,
            Capacity = 30,
            CurrentStrength = 1,
            CreatedAt = DateTime.UtcNow
        };
        var student = new Student
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            FullName = "Existing Student",
            Email = "existing.student@example.com",
            Track = legacyTrack,
            TrackId = legacyTrack.Id,
            Batch = batch,
            BatchId = batch.Id,
            JoinedDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        context.AddRange(legacyTrack, legacyModule, batch, student);
        context.TrackModules.Add(new TrackModule
        {
            Track = legacyTrack,
            TrackId = legacyTrack.Id,
            Module = legacyModule,
            ModuleId = legacyModule.Id,
            Order = 1
        });
        await context.SaveChangesAsync();

        await AxiPlusCatalogSeeder.SeedAsync(context, CancellationToken.None);
        await AxiPlusCatalogSeeder.SeedAsync(context, CancellationToken.None);

        var curriculumTracks = await context.Tracks
            .Where(x => FullStackTrackNames.Contains(x.Name))
            .OrderBy(x => x.Priority)
            .ToListAsync();
        Assert.Equal(4, curriculumTracks.Count);
        Assert.Equal(1, curriculumTracks[0].Id);
        Assert.Equal("Professional & Digital Foundations", curriculumTracks[0].Name);

        var curriculumTrackIds = curriculumTracks.Select(x => x.Id).ToList();
        var curriculumMappings = await context.TrackModules
            .Where(x => curriculumTrackIds.Contains(x.TrackId))
            .ToListAsync();
        Assert.Equal(24, curriculumMappings.Count);

        var curriculumModuleIds = curriculumMappings
            .Select(x => x.ModuleId)
            .Distinct()
            .ToList();
        Assert.Equal(24, curriculumModuleIds.Count);
        Assert.Equal(
            96,
            await context.Lessons.CountAsync(x => curriculumModuleIds.Contains(x.ModuleId)));

        var lessonCounts = await context.Lessons
            .Where(x => curriculumModuleIds.Contains(x.ModuleId))
            .GroupBy(x => x.ModuleId)
            .Select(x => x.Count())
            .ToListAsync();
        Assert.Equal(24, lessonCounts.Count);
        Assert.All(lessonCounts, count => Assert.Equal(4, count));

        Assert.Equal(curriculumTracks[0].Id, batch.TrackId);
        Assert.Equal(curriculumTracks[0].Id, student.TrackId);
        Assert.DoesNotContain(
            curriculumMappings,
            x => x.TrackId == curriculumTracks[0].Id && x.ModuleId == legacyModule.Id);

        var foundationModuleIds = curriculumMappings
            .Where(x => x.TrackId == curriculumTracks[0].Id)
            .OrderBy(x => x.Order)
            .Select(x => x.ModuleId)
            .ToList();
        var assignedModules = await context.StudentModules
            .Where(x => x.StudentId == student.Id && foundationModuleIds.Contains(x.ModuleId))
            .OrderBy(x => foundationModuleIds.IndexOf(x.ModuleId))
            .ToListAsync();
        Assert.Equal(4, assignedModules.Count);
        Assert.True(assignedModules[0].IsUnlocked);
        Assert.All(assignedModules.Skip(1), module => Assert.False(module.IsUnlocked));

        var foundationLessonIds = await context.Lessons
            .Where(x => foundationModuleIds.Contains(x.ModuleId))
            .Select(x => x.Id)
            .ToListAsync();
        Assert.Equal(
            16,
            await context.StudentLessonProgresses.CountAsync(x =>
                x.StudentId == student.Id &&
                foundationLessonIds.Contains(x.LessonId)));
    }

    /// <summary>
    /// Creates an isolated in-memory AxiPlus database for each curriculum test.
    /// </summary>
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
