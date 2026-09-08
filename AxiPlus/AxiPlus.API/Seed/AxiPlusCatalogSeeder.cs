using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using AxiPlus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AxiPlus.API.Seed;

public static class AxiPlusCatalogSeeder
{
    private static readonly IReadOnlyList<TrackSeed> Tracks =
    [
        ..FullStackCurriculumSeedData.Tracks.Select(track => new TrackSeed(
            track.Priority,
            track.Name,
            track.Aliases,
            track.Level,
            track.BatchPrefix,
            track.TargetJobRoles,
            track.CourseDuration,
            track.Modules.Select(module => module.Title).ToList())),
        new(
            4,
            "Full-Stack .NET Development",
            [],
            "Career",
            "FND-",
            ".NET Developer, Backend Developer, Full-Stack Developer",
            "6 months",
            [
                "C# Fundamentals",
                "ASP.NET Core APIs",
                "Entity Framework Core",
                "SQL Server and PostgreSQL",
                "Blazor Web Apps",
                ".NET Capstone Project"
            ]),
        new(
            5,
            "Software Testing and QA",
            [],
            "Career",
            "QA-",
            "Manual Tester, QA Engineer, Automation Tester",
            "4 months",
            [
                "Testing Fundamentals",
                "Manual Test Design",
                "API Testing",
                "Automation Testing",
                "Bug Reporting and QA Process"
            ]),
        new(
            6,
            "Python and Data Analytics",
            ["Data Analytics"],
            "Career",
            "PDA-",
            "Data Analyst, MIS Analyst, Junior Python Developer",
            "5 months",
            [
                "Python Foundations",
                "Excel and SQL",
                "Python for Analysis",
                "Dashboards",
                "Business Case Studies",
                "Analytics Capstone Project"
            ]),
        new(
            7,
            "UI/UX Design",
            [],
            "Career",
            "UIX-",
            "UI Designer, UX Designer, Product Designer",
            "4 months",
            [
                "Design Fundamentals",
                "User Research",
                "Wireframing and Prototyping",
                "Visual Design Systems",
                "Portfolio Project"
            ]),
        new(
            8,
            "Java Full-Stack Development",
            [],
            "Career",
            "JFS-",
            "Java Developer, Spring Boot Developer",
            "6 months",
            [
                "Java Fundamentals",
                "Spring Boot APIs",
                "Hibernate and JPA",
                "Frontend Integration",
                "Java Capstone Project"
            ]),
        new(
            9,
            "Mobile Application Development",
            [],
            "Career",
            "MAD-",
            "Flutter Developer, Mobile App Developer",
            "5 months",
            [
                "Dart Fundamentals",
                "Flutter UI Development",
                "State Management",
                "Mobile API Integration",
                "App Release Project"
            ]),
        new(
            10,
            "Cloud and DevOps",
            [],
            "Career",
            "DEV-",
            "Cloud Support Associate, Junior DevOps Engineer",
            "5 months",
            [
                "Linux and Networking Basics",
                "Cloud Foundations",
                "Docker and Containers",
                "CI/CD Pipelines",
                "Monitoring and Deployment"
            ]),
        new(
            11,
            "Cybersecurity",
            [],
            "Career",
            "CYB-",
            "SOC Analyst, Security Support Associate",
            "6 months",
            [
                "Security Fundamentals",
                "Networking for Security",
                "SOC Operations",
                "Vulnerability Assessment",
                "Incident Response Lab"
            ]),
        new(
            12,
            "AI and Machine Learning",
            ["AI/ML"],
            "Career",
            "AIM-",
            "Junior AI Developer, ML Intern, AI Application Developer",
            "6 months",
            [
                "Python Foundations",
                "Machine Learning Basics",
                "Model Evaluation",
                "AI Application Development",
                "AI Project Lab"
            ]),
        new(
            13,
            "Business Analysis",
            [],
            "Career",
            "BA-",
            "Junior Business Analyst, Functional Analyst",
            "3 months",
            [
                "Business Analysis Fundamentals",
                "Requirement Gathering",
                "Process Mapping",
                "Documentation and User Stories",
                "Stakeholder Communication"
            ]),
        new(
            14,
            "Technical Support and Networking",
            [],
            "Career",
            "TSN-",
            "IT Support Engineer, System Support Associate",
            "3 months",
            [
                "Computer Hardware and OS Basics",
                "Networking Fundamentals",
                "Troubleshooting Workflows",
                "Ticketing and Support Process",
                "System Support Lab"
            ])
    ];

    /// <summary>
    /// Performs the seed operation for AxiPlusCatalogSeeder.
    /// </summary>
    public static async Task SeedAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        await SynchronizeIdentitySequencesAsync(context, cancellationToken);

        foreach (var trackSeed in Tracks)
        {
            var trackNames = new[] { trackSeed.Name }
                .Concat(trackSeed.Aliases)
                .ToList();
            var matchingTracks = await context.Tracks
                .Include(x => x.TrackModules)
                .Where(
                    x => trackNames.Contains(x.Name))
                .ToListAsync(cancellationToken);
            var track = matchingTracks
                .FirstOrDefault(x => x.Name == trackSeed.Name) ??
                matchingTracks.FirstOrDefault();

            if (track != null)
            {
                await MergeDuplicateTracksAsync(
                    context,
                    track,
                    matchingTracks.Where(x => x.Id != track.Id).ToList(),
                    cancellationToken);
            }

            if (track == null)
            {
                track = new Track
                {
                    Name = trackSeed.Name,
                    Level = trackSeed.Level,
                    Priority = trackSeed.Priority,
                    TargetJobRoles = trackSeed.TargetJobRoles,
                    CourseDuration = trackSeed.CourseDuration,
                    BatchPrefix = trackSeed.BatchPrefix,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Tracks.Add(track);
                await context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                track.Name = trackSeed.Name;
                track.Level = trackSeed.Level;
                track.Priority = trackSeed.Priority;
                track.TargetJobRoles = trackSeed.TargetJobRoles;
                track.CourseDuration = trackSeed.CourseDuration;
                track.BatchPrefix = string.IsNullOrWhiteSpace(track.BatchPrefix)
                    ? trackSeed.BatchPrefix
                    : track.BatchPrefix;
                track.IsActive = true;
            }

            var curriculumTrack = FullStackCurriculumSeedData.Tracks
                .FirstOrDefault(x => x.Name == trackSeed.Name);
            var desiredModuleIds = new List<int>();
            var order = 1;
            foreach (var moduleTitle in trackSeed.Modules)
            {
                var curriculumModule = curriculumTrack?.Modules
                    .FirstOrDefault(x => x.Title == moduleTitle);
                var module = await context.Modules
                    .FirstOrDefaultAsync(x => x.Title == moduleTitle, cancellationToken);

                if (module == null)
                {
                    module = new Module
                    {
                        Title = moduleTitle,
                        Description = curriculumModule?.Description ?? $"{moduleTitle} learning module.",
                        IsPublished = true,
                        IsActive = true,
                        Order = order,
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Modules.Add(module);
                    await context.SaveChangesAsync(cancellationToken);
                }
                else
                {
                    module.Description = curriculumModule?.Description ?? module.Description;
                    module.IsPublished = true;
                    module.IsActive = true;
                    module.Order = module.Order == 0 ? order : module.Order;
                }

                desiredModuleIds.Add(module.Id);

                if (curriculumModule != null)
                {
                    await EnsureLessonsAsync(
                        context,
                        module,
                        curriculumModule,
                        cancellationToken);
                }

                var mapping = context.TrackModules.Local.FirstOrDefault(
                        x => x.TrackId == track.Id && x.ModuleId == module.Id) ??
                    await context.TrackModules.FirstOrDefaultAsync(
                        x => x.TrackId == track.Id && x.ModuleId == module.Id,
                        cancellationToken);

                if (mapping == null)
                {
                    context.TrackModules.Add(new TrackModule
                    {
                        TrackId = track.Id,
                        ModuleId = module.Id,
                        Order = order
                    });
                }
                else
                {
                    mapping.Order = order;
                }

                order++;
            }

            if (curriculumTrack?.ReplaceModuleMappings == true)
            {
                var obsoleteMappings = await context.TrackModules
                    .Where(x =>
                        x.TrackId == track.Id &&
                        !desiredModuleIds.Contains(x.ModuleId))
                    .ToListAsync(cancellationToken);
                context.TrackModules.RemoveRange(obsoleteMappings);
            }

            await context.SaveChangesAsync(cancellationToken);

            if (curriculumTrack?.ReplaceModuleMappings == true)
            {
                await StudentCurriculumSynchronizer.SynchronizeTrackAsync(
                    context,
                    track.Id,
                    unlockFirstModule: true,
                    cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
        }
    }

    /// <summary>
    /// Creates or updates the four published lessons that belong to an approved curriculum module.
    /// </summary>
    private static async Task EnsureLessonsAsync(
        AppDbContext context,
        Module module,
        CatalogModuleSeed moduleSeed,
        CancellationToken cancellationToken)
    {
        var existingLessons = await context.Lessons
            .Where(x => x.ModuleId == module.Id)
            .ToListAsync(cancellationToken);

        foreach (var lessonSeed in moduleSeed.Lessons)
        {
            var lesson = existingLessons.FirstOrDefault(x => x.LessonCode == lessonSeed.Code) ??
                existingLessons.FirstOrDefault(x =>
                    x.Order == lessonSeed.Order &&
                    x.Title == lessonSeed.Title);

            if (lesson == null)
            {
                lesson = new Lesson
                {
                    Id = Guid.NewGuid(),
                    ModuleId = module.Id,
                    CreatedAt = DateTime.UtcNow
                };
                context.Lessons.Add(lesson);
                existingLessons.Add(lesson);
            }

            lesson.Title = lessonSeed.Title;
            lesson.Description = $"Evidence: {lessonSeed.EvidenceProduced}.";
            lesson.Content = $"{lessonSeed.Title}\n\nEvidence to produce: {lessonSeed.EvidenceProduced}.\n\nUse mentor explanation, guided practice, independent application, and feedback-based improvement.";
            lesson.LessonCode = lessonSeed.Code;
            lesson.LessonType = lessonSeed.Order switch
            {
                1 => "Guided Lab",
                2 => "Practice",
                3 => "Applied Build",
                _ => "Checkpoint"
            };
            lesson.Difficulty = moduleSeed.Number <= 10
                ? "Beginner"
                : moduleSeed.Number <= 18
                    ? "Intermediate"
                    : "Career Readiness";
            lesson.EstimatedDurationMinutes = 90;
            lesson.Order = lessonSeed.Order;
            lesson.IsPublished = true;
            lesson.Status = "Published";
            lesson.PublishedAt ??= DateTime.UtcNow;
            lesson.UpdatedAt = DateTime.UtcNow;
            lesson.LearningOutcomesJson = JsonSerializer.Serialize(
                new[] { $"Demonstrate {lessonSeed.Title}." });
        }
    }
    /// <summary>
    /// Performs the merge duplicate tracks operation for AxiPlusCatalogSeeder.
    /// </summary>
    private static async Task MergeDuplicateTracksAsync(
        AppDbContext context,
        Track canonicalTrack,
        IReadOnlyList<Track> duplicateTracks,
        CancellationToken cancellationToken)
    {
        if (duplicateTracks.Count == 0)
        {
            return;
        }

        foreach (var duplicateTrack in duplicateTracks)
        {
            await context.Students
                .Where(x => x.TrackId == duplicateTrack.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.TrackId,
                        canonicalTrack.Id),
                    cancellationToken);

            await context.Batches
                .Where(x => x.TrackId == duplicateTrack.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.TrackId,
                        canonicalTrack.Id),
                    cancellationToken);

            foreach (var duplicateMapping in duplicateTrack.TrackModules.ToList())
            {
                var mappingExists =
                    canonicalTrack.TrackModules.Any(
                        x => x.ModuleId == duplicateMapping.ModuleId) ||
                    context.TrackModules.Local.Any(
                        x => x.TrackId == canonicalTrack.Id &&
                            x.ModuleId == duplicateMapping.ModuleId) ||
                    await context.TrackModules.AnyAsync(
                        x => x.TrackId == canonicalTrack.Id &&
                            x.ModuleId == duplicateMapping.ModuleId,
                        cancellationToken);

                context.TrackModules.Remove(duplicateMapping);

                if (!mappingExists)
                {
                    var newMapping = new TrackModule
                    {
                        TrackId = canonicalTrack.Id,
                        ModuleId = duplicateMapping.ModuleId,
                        Order = duplicateMapping.Order
                    };

                    context.TrackModules.Add(newMapping);
                    canonicalTrack.TrackModules.Add(newMapping);
                }
            }

            context.Tracks.Remove(duplicateTrack);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Synchronizes identity sequences for AxiPlusCatalogSeeder.
    /// </summary>
    private static async Task SynchronizeIdentitySequencesAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        if (!context.Database.IsNpgsql())
        {
            return;
        }

        await context.Database.ExecuteSqlRawAsync(
            """
            SELECT setval(
                pg_get_serial_sequence('"Tracks"', 'Id'),
                COALESCE((SELECT MAX("Id") FROM "Tracks"), 1),
                (SELECT COUNT(*) > 0 FROM "Tracks"));

            SELECT setval(
                pg_get_serial_sequence('"Modules"', 'Id'),
                COALESCE((SELECT MAX("Id") FROM "Modules"), 1),
                (SELECT COUNT(*) > 0 FROM "Modules"));
            """,
            cancellationToken);
    }

    private sealed record TrackSeed(
        int Priority,
        string Name,
        IReadOnlyList<string> Aliases,
        string Level,
        string BatchPrefix,
        string TargetJobRoles,
        string CourseDuration,
        IReadOnlyList<string> Modules);
}
