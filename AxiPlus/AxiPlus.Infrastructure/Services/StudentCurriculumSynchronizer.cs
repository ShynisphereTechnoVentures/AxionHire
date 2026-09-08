using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

/// <summary>
/// Keeps student module and lesson-progress rows aligned with the curriculum assigned to a track.
/// </summary>
public static class StudentCurriculumSynchronizer
{
    /// <summary>
    /// Synchronizes every existing student on a track after its curriculum changes.
    /// </summary>
    public static async Task SynchronizeTrackAsync(
        AppDbContext context,
        int trackId,
        bool unlockFirstModule,
        CancellationToken cancellationToken)
    {
        var students = await context.Students
            .Where(x => x.TrackId == trackId)
            .ToListAsync(cancellationToken);

        foreach (var student in students)
        {
            await SynchronizeStudentAsync(
                context,
                student,
                unlockFirstModule,
                cancellationToken);
        }
    }

    /// <summary>
    /// Adds missing module assignments and lesson-progress rows for one student without deleting prior evidence.
    /// </summary>
    public static async Task SynchronizeStudentAsync(
        AppDbContext context,
        Student student,
        bool unlockFirstModule,
        CancellationToken cancellationToken)
    {
        var moduleIds = await context.TrackModules
            .Where(x => x.TrackId == student.TrackId)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.ModuleId)
            .Select(x => x.ModuleId)
            .ToListAsync(cancellationToken);

        if (moduleIds.Count == 0)
        {
            return;
        }

        var existingModules = await context.StudentModules
            .Where(x => x.StudentId == student.Id)
            .ToListAsync(cancellationToken);
        var lessonIdsByModule = (await context.Lessons
                .Where(x => moduleIds.Contains(x.ModuleId))
                .OrderBy(x => x.Order)
                .Select(x => new { x.ModuleId, x.Id })
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.ModuleId)
            .ToDictionary(x => x.Key, x => x.Select(lesson => lesson.Id).ToList());
        var curriculumLessonIds = lessonIdsByModule
            .SelectMany(x => x.Value)
            .ToList();
        var existingLessonIds = await context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == student.Id &&
                curriculumLessonIds.Contains(x.LessonId))
            .Select(x => x.LessonId)
            .ToHashSetAsync(cancellationToken);

        for (var index = 0; index < moduleIds.Count; index++)
        {
            var moduleId = moduleIds[index];
            var existing = existingModules.FirstOrDefault(x => x.ModuleId == moduleId);
            var shouldUnlock = unlockFirstModule && index == 0;

            if (existing == null)
            {
                existing = new StudentModule
                {
                    Id = Guid.NewGuid(),
                    StudentId = student.Id,
                    ModuleId = moduleId,
                    IsUnlocked = shouldUnlock,
                    IsCompleted = false,
                    ExamPassed = false,
                    ExamAttempts = 0,
                    ProgressPercentage = 0,
                    Status = shouldUnlock ? ModuleStatus.Active : ModuleStatus.Locked,
                    AssignedAt = DateTime.UtcNow
                };
                context.StudentModules.Add(existing);
                existingModules.Add(existing);
            }
            else if (shouldUnlock && !existing.IsCompleted)
            {
                existing.IsUnlocked = true;
                existing.Status = ModuleStatus.Active;
            }

            if (!lessonIdsByModule.TryGetValue(moduleId, out var lessonIds))
            {
                continue;
            }

            AddMissingLessonProgress(
                context,
                student.Id,
                lessonIds,
                existingLessonIds);
        }
    }
    /// <summary>
    /// Synchronizes lesson-progress rows for one module during enrollment or track movement.
    /// </summary>
    public static async Task SynchronizeModuleLessonsAsync(
        AppDbContext context,
        Guid studentId,
        int moduleId,
        CancellationToken cancellationToken)
    {
        var lessonIds = await context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var existingLessonIds = await context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == studentId &&
                lessonIds.Contains(x.LessonId))
            .Select(x => x.LessonId)
            .ToHashSetAsync(cancellationToken);

        AddMissingLessonProgress(context, studentId, lessonIds, existingLessonIds);
    }

    /// <summary>
    /// Adds pending lesson-progress entities for lesson IDs the student has not received yet.
    /// </summary>
    private static void AddMissingLessonProgress(
        AppDbContext context,
        Guid studentId,
        IEnumerable<Guid> lessonIds,
        ISet<Guid> existingLessonIds)
    {
        foreach (var lessonId in lessonIds.Where(x => !existingLessonIds.Contains(x)))
        {
            context.StudentLessonProgresses.Add(new StudentLessonProgress
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                LessonId = lessonId,
                Status = LessonStatus.Pending,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow
            });
            existingLessonIds.Add(lessonId);
        }
    }
}
