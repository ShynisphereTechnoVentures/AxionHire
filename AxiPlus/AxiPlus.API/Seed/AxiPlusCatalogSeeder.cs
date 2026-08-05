using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Seed;

public static class AxiPlusCatalogSeeder
{
    private static readonly IReadOnlyList<TrackSeed> Tracks =
    [
        new(
            "Foundation",
            "Foundation",
            "FDN-",
            [
                "Orientation",
                "Programming Basics",
                "Git and GitHub",
                "Web Fundamentals",
                "Aptitude Basics",
                "Communication Basics"
            ]),
        new(
            "Full Stack Development",
            "Career",
            "FSD-",
            [
                "HTML CSS JavaScript",
                "Backend APIs",
                "Databases",
                "Cloud Deployment",
                "Capstone Project"
            ]),
        new(
            "Data Analytics",
            "Career",
            "DAT-",
            [
                "Excel and SQL",
                "Python for Analysis",
                "Dashboards",
                "Business Case Studies"
            ]),
        new(
            "AI/ML",
            "Career",
            "AIML-",
            [
                "Python Foundations",
                "Machine Learning Basics",
                "Model Evaluation",
                "AI Project Lab"
            ]),
        new(
            "Placement Readiness",
            "Placement",
            "PLC-",
            [
                "Resume Readiness",
                "Interview Communication",
                "Coding Interview Prep",
                "Mock Interview Review"
            ])
    ];

    public static async Task SeedAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        await SynchronizeIdentitySequencesAsync(context, cancellationToken);

        foreach (var trackSeed in Tracks)
        {
            var track = await context.Tracks
                .Include(x => x.TrackModules)
                .FirstOrDefaultAsync(x => x.Name == trackSeed.Name, cancellationToken);

            if (track == null)
            {
                track = new Track
                {
                    Name = trackSeed.Name,
                    Level = trackSeed.Level,
                    BatchPrefix = trackSeed.BatchPrefix,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Tracks.Add(track);
                await context.SaveChangesAsync(cancellationToken);
            }
            else
            {
                track.Level = trackSeed.Level;
                track.BatchPrefix = string.IsNullOrWhiteSpace(track.BatchPrefix)
                    ? trackSeed.BatchPrefix
                    : track.BatchPrefix;
                track.IsActive = true;
            }

            var order = 1;
            foreach (var moduleTitle in trackSeed.Modules)
            {
                var module = await context.Modules
                    .FirstOrDefaultAsync(x => x.Title == moduleTitle, cancellationToken);

                if (module == null)
                {
                    module = new Module
                    {
                        Title = moduleTitle,
                        Description = $"{moduleTitle} learning module.",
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
                    module.IsPublished = true;
                    module.IsActive = true;
                    module.Order = module.Order == 0 ? order : module.Order;
                }

                var mappingExists = await context.TrackModules.AnyAsync(
                    x => x.TrackId == track.Id && x.ModuleId == module.Id,
                    cancellationToken);

                if (!mappingExists)
                {
                    context.TrackModules.Add(new TrackModule
                    {
                        TrackId = track.Id,
                        ModuleId = module.Id,
                        Order = order
                    });
                }

                order++;
            }

            await context.SaveChangesAsync(cancellationToken);
        }
    }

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
        string Name,
        string Level,
        string BatchPrefix,
        IReadOnlyList<string> Modules);
}
