using AxiPlus.Application.DTOs.Modules;
using AxiPlus.Application.Interfaces;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class ModuleService : IModuleService
{
    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance of ModuleService.
    /// </summary>
    public ModuleService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves student modules for ModuleService.
    /// </summary>
    public async Task<List<StudentModuleDto>> GetStudentModulesAsync(Guid studentUserId)
    {
        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        var currentTrackModules = await _context.TrackModules
            .Include(x => x.Module)
            .Where(x => x.TrackId == student.TrackId)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Module.Order)
            .ThenBy(x => x.ModuleId)
            .ToListAsync();
        var currentTrackModuleIds = currentTrackModules
            .Select(x => x.ModuleId)
            .ToList();
        var moduleOrder = currentTrackModules
            .Select((x, index) => new { x.ModuleId, Order = index + 1 })
            .ToDictionary(x => x.ModuleId, x => x.Order);

        foreach (var moduleId in currentTrackModuleIds)
        {
            await SynchronizeModuleProgressAsync(student.Id, moduleId);
        }

        await UnlockEligibleModulesAsync(student.Id, student.TrackId);

        await _context.SaveChangesAsync();

        var modules = await _context.StudentModules
            .Include(x => x.Module)
            .Where(x =>
                x.StudentId == student.Id &&
                currentTrackModuleIds.Contains(x.ModuleId))
            .Select(x => new StudentModuleDto
            {
                ModuleId = x.ModuleId,
                Title = x.Module.Title,
                Description = x.Module.Description,
                Order = x.Module.Order,
                LessonCount = x.Module.Lessons.Count,
                IsUnlocked = x.IsUnlocked,
                IsCompleted = x.IsCompleted,
                ProgressPercentage = x.ProgressPercentage,
                Status = x.Status
            })
            .ToListAsync();

        return modules
            .OrderBy(x => moduleOrder.GetValueOrDefault(x.ModuleId, int.MaxValue))
            .ToList();
    }

    /// <summary>
    /// Retrieves all for ModuleService.
    /// </summary>
    public async Task<List<ModuleDto>> GetAllAsync()
    {
        return await _context.Modules
            .Select(x => new ModuleDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                IsPublished = x.IsPublished,
                LessonCount = x.Lessons.Count,
                Order = x.Order
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves by id for ModuleService.
    /// </summary>
    public async Task<ModuleDto?> GetByIdAsync(int id)
    {
        return await _context.Modules
            .Where(x => x.Id == id)
            .Select(x => new ModuleDto
            {
                Id = x.Id,
                Title = x.Title,
                Description = x.Description,
                IsPublished = x.IsPublished,
                Order = x.Order,
                LessonCount = x.Lessons.Count
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Creates data for ModuleService.
    /// </summary>
    public async Task<ModuleDto> CreateAsync(CreateModuleDto dto)
    {
        var module = new Module
        {
            Title = dto.Title,
            Description = dto.Description,
            IsPublished = dto.IsPublished
        };

        _context.Modules.Add(module);

        await _context.SaveChangesAsync();

        return new ModuleDto
        {
            Id = module.Id,
            Title = module.Title,
            Description = module.Description,
            IsPublished = module.IsPublished,
            Order = module.Order,
            LessonCount = 0
        };
    }

    /// <summary>
    /// Deletes data for ModuleService.
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var module = await _context.Modules
            .FirstOrDefaultAsync(x => x.Id == id);

        if (module == null)
        {
            return false;
        }

        _context.Modules.Remove(module);

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Retrieves module details for ModuleService.
    /// </summary>
    public async Task<ModuleDetailsDto>
    GetModuleDetailsAsync(
        Guid studentUserId,
        int moduleId)
    {
        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        var progressSnapshot =
            await SynchronizeModuleProgressAsync(student.Id, moduleId);

        await UnlockEligibleModulesAsync(student.Id, student.TrackId);

        await _context.SaveChangesAsync();

        var studentModule = await _context.StudentModules
            .Include(x => x.Module)
            .FirstAsync(x =>
                x.StudentId == student.Id &&
                x.ModuleId == moduleId);

        var lessons = await _context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .OrderBy(x => x.Order)
            .ToListAsync();

        var lessonProgress = await _context
            .StudentLessonProgresses
            .Where(x => x.StudentId == student.Id)
            .ToListAsync();

        return new ModuleDetailsDto
        {
            ModuleId = studentModule.ModuleId,

            Title = studentModule.Module.Title,

            Description = studentModule.Module.Description,

            ProgressPercentage =
                progressSnapshot.ProgressPercentage,

            Lessons = lessons.Select(lesson =>
            {
                var progress = lessonProgress
                    .FirstOrDefault(x =>
                        x.LessonId == lesson.Id);

                return new LessonProgressDto
                {
                    LessonId = lesson.Id,

                    Title = lesson.Title,

                    Description =
                        lesson.Description,

                    Order = lesson.Order,

                    Status =
                        progress?.Status
                        ?? Domain.Enums.LessonStatus.Pending,

                    IsCompleted =
                        IsLessonProgressCompleted(progress)
                };
            }).ToList()
        };
    }

    /// <summary>
    /// Synchronizes module progress for ModuleService.
    /// </summary>
    private async Task<ModuleProgressSnapshot> SynchronizeModuleProgressAsync(
        Guid studentId,
        int moduleId)
    {
        var totalLessons = await _context.Lessons
            .CountAsync(x => x.ModuleId == moduleId);

        var lessonProgress = await _context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == studentId &&
                x.Lesson.ModuleId == moduleId)
            .ToListAsync();

        foreach (var progress in lessonProgress
            .Where(x => x.Status == LessonStatus.Completed && !x.IsCompleted))
        {
            progress.IsCompleted = true;
        }

        var completedLessons = lessonProgress
            .Count(IsLessonProgressCompleted);

        var progressPercentage = totalLessons == 0
            ? 0
            : Math.Round((decimal)completedLessons * 100 / totalLessons, 2);

        var studentModule = await _context.StudentModules
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.ModuleId == moduleId);

        if (studentModule != null)
        {
            studentModule.ProgressPercentage = progressPercentage;
            studentModule.IsCompleted =
                totalLessons > 0 &&
                completedLessons >= totalLessons;

            if (studentModule.IsCompleted)
            {
                studentModule.Status = ModuleStatus.Completed;
                studentModule.CompletedAt ??= DateTime.UtcNow;
            }
            else
            {
                studentModule.CompletedAt = null;

                if (studentModule.IsUnlocked &&
                    studentModule.Status is ModuleStatus.Locked or ModuleStatus.Completed)
                {
                    studentModule.Status = ModuleStatus.Active;
                }
            }
        }

        return new ModuleProgressSnapshot(
            totalLessons,
            completedLessons,
            progressPercentage);
    }

    /// <summary>
    /// Performs the unlock eligible modules operation for ModuleService.
    /// </summary>
    private async Task UnlockEligibleModulesAsync(
        Guid studentId,
        int trackId)
    {
        var orderedModuleIds = await _context.TrackModules
            .Include(x => x.Module)
            .Where(x => x.TrackId == trackId)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Module.Order)
            .ThenBy(x => x.ModuleId)
            .Select(x => x.ModuleId)
            .ToListAsync();

        if (orderedModuleIds.Count == 0)
        {
            return;
        }

        var examRequiredModuleIds = await _context.ModuleExaminations
            .Where(x => x.IsPublished && orderedModuleIds.Contains(x.ModuleId))
            .Select(x => x.ModuleId)
            .ToHashSetAsync();

        var studentModules = await _context.StudentModules
            .Where(x =>
                x.StudentId == studentId &&
                orderedModuleIds.Contains(x.ModuleId))
            .ToListAsync();
        var studentModuleById = studentModules
            .ToDictionary(x => x.ModuleId);

        for (var index = 0; index < orderedModuleIds.Count; index++)
        {
            if (!studentModuleById.TryGetValue(
                orderedModuleIds[index],
                out var studentModule))
            {
                continue;
            }

            var shouldUnlock = index == 0 ||
                studentModuleById.TryGetValue(
                    orderedModuleIds[index - 1],
                    out var previousModule) &&
                previousModule.IsCompleted &&
                (!examRequiredModuleIds.Contains(previousModule.ModuleId) || previousModule.ExamPassed);

            if (!shouldUnlock)
            {
                continue;
            }

            studentModule.IsUnlocked = true;

            if (studentModule.Status == ModuleStatus.Locked)
            {
                studentModule.Status = studentModule.IsCompleted
                    ? ModuleStatus.Completed
                    : ModuleStatus.Active;
            }
        }
    }

    /// <summary>
    /// Determines whether is lesson progress completed for ModuleService.
    /// </summary>
    private static bool IsLessonProgressCompleted(
        StudentLessonProgress? progress) =>
        progress != null &&
        (progress.IsCompleted || progress.Status == LessonStatus.Completed);

    private sealed record ModuleProgressSnapshot(
        int TotalLessons,
        int CompletedLessons,
        decimal ProgressPercentage);
}
