using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Seed;

/// <summary>
/// Publishes the curriculum-defined weekly rhythm for foundation-track batches.
/// </summary>
public static class AxiPlusCurriculumTimetableSeeder
{
    private const string FoundationTrackName = "Professional & Digital Foundations";

    private static readonly IReadOnlyList<TimetableTemplate> Schedule =
    [
        new(DayOfWeek.Monday, 9, 0, 10, 30, "Class A - Concepts & Guided Lab",
            TimetableActivityType.Class, "90 min mentor-led",
            "Concept model, worked example, retrieval practice, and guided lab.",
            "Virtual Classroom", "/student/liveclasses"),
        new(DayOfWeek.Monday, 17, 0, 17, 45, "AxiForge Daily Practice",
            TimetableActivityType.Practice, "45 min independent practice",
            "AxiForge roadmap practice, spaced retrieval, or coding problem.",
            "AxiForge", "/student/practice"),
        new(DayOfWeek.Tuesday, 17, 0, 17, 45, "AxiForge Daily Practice",
            TimetableActivityType.Practice, "45 min independent practice",
            "AxiForge roadmap practice, spaced retrieval, or coding problem.",
            "AxiForge", "/student/practice"),
        new(DayOfWeek.Wednesday, 9, 0, 10, 30, "Class B - Workshop & Debugging",
            TimetableActivityType.Class, "90 min workshop",
            "Paired practice, debugging, code review, and targeted coaching.",
            "Virtual Workshop", "/student/liveclasses"),
        new(DayOfWeek.Wednesday, 17, 0, 17, 45, "AxiForge Daily Practice",
            TimetableActivityType.Practice, "45 min independent practice",
            "AxiForge roadmap practice, spaced retrieval, or coding problem.",
            "AxiForge", "/student/practice"),
        new(DayOfWeek.Thursday, 17, 0, 17, 45, "AxiForge Daily Practice",
            TimetableActivityType.Practice, "45 min independent practice",
            "AxiForge roadmap practice, spaced retrieval, or coding problem.",
            "AxiForge", "/student/practice"),
        new(DayOfWeek.Friday, 9, 0, 10, 30, "Class C - Project Studio & Demo",
            TimetableActivityType.Class, "90 min studio",
            "Project integration, demo, feedback, and planning.",
            "Project Studio", "/student/liveclasses"),
        new(DayOfWeek.Friday, 17, 0, 17, 45, "AxiForge Daily Practice",
            TimetableActivityType.Practice, "45 min independent practice",
            "AxiForge roadmap practice, spaced retrieval, or coding problem.",
            "AxiForge", "/student/practice"),
        new(DayOfWeek.Saturday, 10, 0, 12, 0, "Weekly Reviewed Assignment",
            TimetableActivityType.Assignment, "2 hr reviewed assignment",
            "Reviewed assignment or project increment plus reflection.",
            "AxiPlus Assignments", "/student/assignments")
    ];

    private static readonly HashSet<string> ManagedTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "HTML & Semantic Structure",
        "CSS Layout & Responsive Design",
        "JavaScript Fundamentals",
        "Guided Practice Lab",
        "Weekly Assignment Review",
        "Class A - Concepts & Guided Lab",
        "Class B - Workshop & Debugging",
        "Class C - Project Studio & Demo",
        "AxiForge Daily Practice",
        "Weekly Reviewed Assignment"
    };

    /// <summary>
    /// Replaces only an empty, legacy-demo, or previously curriculum-managed schedule.
    /// Administrator-created custom schedules are preserved.
    /// </summary>
    public static async Task SeedAsync(
        AppDbContext context,
        CancellationToken cancellationToken = default)
    {
        var batches = await context.Batches
            .Include(x => x.Track)
            .Include(x => x.TimetableEntries)
            .Where(x => x.Track.Name == FoundationTrackName)
            .ToListAsync(cancellationToken);

        var changed = false;

        foreach (var batch in batches)
        {
            var existing = batch.TimetableEntries.ToList();

            if (MatchesCurriculumSchedule(existing) ||
                existing.Any(x => !ManagedTitles.Contains(x.Title)))
            {
                continue;
            }

            context.BatchTimetableEntries.RemoveRange(existing);
            context.BatchTimetableEntries.AddRange(
                Schedule.Select(x => x.CreateEntry(batch.Id)));
            changed = true;
        }

        if (changed)
        {
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Checks whether a stored batch schedule already matches the current curriculum version.
    /// </summary>
    private static bool MatchesCurriculumSchedule(
        IReadOnlyCollection<BatchTimetableEntry> entries)
    {
        return entries.Count == Schedule.Count && Schedule.All(template =>
            entries.Any(entry => template.Matches(entry)));
    }

    private sealed record TimetableTemplate(
        DayOfWeek Day,
        int StartHour,
        int StartMinute,
        int EndHour,
        int EndMinute,
        string Title,
        TimetableActivityType ActivityType,
        string Format,
        string Purpose,
        string Location,
        string Link)
    {
        /// <summary>
        /// Creates a persisted timetable entry for a specific batch.
        /// </summary>
        public BatchTimetableEntry CreateEntry(Guid batchId) => new()
        {
            BatchId = batchId,
            DayOfWeek = Day,
            StartTime = new TimeOnly(StartHour, StartMinute),
            EndTime = new TimeOnly(EndHour, EndMinute),
            Title = Title,
            ActivityType = ActivityType,
            Format = Format,
            Purpose = Purpose,
            Location = Location,
            MeetingLink = Link
        };

        /// <summary>
        /// Compares one stored entry with this curriculum slot.
        /// </summary>
        public bool Matches(BatchTimetableEntry entry) =>
            entry.DayOfWeek == Day &&
            entry.StartTime == new TimeOnly(StartHour, StartMinute) &&
            entry.EndTime == new TimeOnly(EndHour, EndMinute) &&
            entry.Title == Title &&
            entry.ActivityType == ActivityType &&
            entry.Format == Format &&
            entry.Purpose == Purpose &&
            entry.Location == Location &&
            entry.MeetingLink == Link;
    }
}
