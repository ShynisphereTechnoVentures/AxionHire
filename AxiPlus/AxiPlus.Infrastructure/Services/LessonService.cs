using System.Text.Json;
using AxiPlus.Application.DTOs.LessonEditor;
using AxiPlus.Application.DTOs.Lessons;
using AxiPlus.Application.Interfaces;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class LessonService : ILessonService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _context;

    /// <summary>
    /// Initializes a new instance of LessonService.
    /// </summary>
    public LessonService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Retrieves by module for LessonService.
    /// </summary>
    public async Task<List<LessonDto>> GetByModuleAsync(int moduleId)
    {
        return await _context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .OrderBy(x => x.Order)
            .Select(x => new LessonDto
            {
                Id = x.Id,
                ModuleId = x.ModuleId,
                Title = x.Title,
                Content = x.Content,
                Order = x.Order,
                PracticeLink = x.PracticeLink,
                IsPublished = x.IsPublished
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves by id for LessonService.
    /// </summary>
    public async Task<LessonDto?> GetByIdAsync(Guid id)
    {
        return await _context.Lessons
            .Where(x => x.Id == id)
            .Select(x => new LessonDto
            {
                Id = x.Id,
                ModuleId = x.ModuleId,
                Title = x.Title,
                Content = x.Content,
                Order = x.Order,
                PracticeLink = x.PracticeLink,
                IsPublished = x.IsPublished
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Creates data for LessonService.
    /// </summary>
    public async Task<LessonDto> CreateAsync(CreateLessonDto dto)
    {
        var lesson = new Lesson
        {
            ModuleId = dto.ModuleId,
            Title = dto.Title,
            Content = dto.Content,
            Order = dto.Order,
            PracticeLink = dto.PracticeLink,
            IsPublished = dto.IsPublished
        };

        _context.Lessons.Add(lesson);

        await _context.SaveChangesAsync();

        return new LessonDto
        {
            Id = lesson.Id,
            ModuleId = lesson.ModuleId,
            Title = lesson.Title,
            Content = lesson.Content,
            Order = lesson.Order,
            IsPublished = lesson.IsPublished
        };
    }

    /// <summary>
    /// Retrieves lesson details for LessonService.
    /// </summary>
    public async Task<LessonDetailsDto> GetLessonDetailsAsync(Guid studentUserId, Guid lessonId)
    {
        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        var lesson = await _context.Lessons
            .FirstAsync(x => x.Id == lessonId);

        var progress = await _context
            .StudentLessonProgresses
            .FirstOrDefaultAsync(x =>
                x.StudentId == student.Id &&
                x.LessonId == lessonId);

        return new LessonDetailsDto
        {
            LessonId = lesson.Id,

            ModuleId = lesson.ModuleId,

            Title = lesson.Title,

            Description = lesson.Description,

            Content = lesson.Content,

            PracticeLink =
                lesson.PracticeLink ?? "",

            Blocks = DeserializeBlocks(lesson.ContentBlocksJson),

            ReviewedBlockIds =
                DeserializeBlockIds(progress?.ReviewedBlockIdsJson),

            Status =
                progress?.Status
                ?? LessonStatus.Pending,

            IsCompleted =
                progress?.IsCompleted
                ?? false
        };
    }

    /// <summary>
    /// Starts lesson for LessonService.
    /// </summary>
    public async Task StartLessonAsync(Guid studentUserId, Guid lessonId)
    {
        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        var progress = await GetOrCreateProgressAsync(student.Id, lessonId);

        if (progress.Status == LessonStatus.Pending)
        {
            progress.Status = LessonStatus.LiveSessionPending;
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Completes lesson for LessonService.
    /// </summary>
    public async Task CompleteLessonAsync(Guid studentUserId, Guid lessonId)
    {
        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        var progress = await GetOrCreateProgressAsync(student.Id, lessonId);

        progress.Status = LessonStatus.Completed;
        progress.IsCompleted = true;

        await UpdateModuleProgressAsync(student.Id, lessonId);

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Marks block reviewed for LessonService.
    /// </summary>
    public async Task<List<string>> MarkBlockReviewedAsync(
        Guid studentUserId,
        Guid lessonId,
        string blockId)
    {
        if (string.IsNullOrWhiteSpace(blockId))
        {
            return new List<string>();
        }

        var student = await _context.Students
            .FirstAsync(x => x.UserId == studentUserId);

        _ = await _context.Lessons
            .FirstAsync(x => x.Id == lessonId);

        var progress = await GetOrCreateProgressAsync(student.Id, lessonId);
        var reviewedBlockIds = DeserializeBlockIds(progress.ReviewedBlockIdsJson)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        reviewedBlockIds.Add(blockId.Trim());

        var savedIds = reviewedBlockIds
            .OrderBy(x => x)
            .ToList();

        progress.ReviewedBlockIdsJson =
            JsonSerializer.Serialize(savedIds, JsonOptions);
        progress.LastBlockReviewedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return savedIds;
    }

    /// <summary>
    /// Performs the deserialize blocks operation for LessonService.
    /// </summary>
    private static List<LessonContentBlockDto> DeserializeBlocks(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<LessonContentBlockDto>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<LessonContentBlockDto>>(
                json,
                JsonOptions)
                ?? new List<LessonContentBlockDto>();
        }
        catch (JsonException)
        {
            return new List<LessonContentBlockDto>();
        }
    }

    /// <summary>
    /// Performs the deserialize block ids operation for LessonService.
    /// </summary>
    private static List<string> DeserializeBlockIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(
                json,
                JsonOptions)
                ?.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
                ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }

    /// <summary>
    /// Retrieves or create progress for LessonService.
    /// </summary>
    private async Task<StudentLessonProgress> GetOrCreateProgressAsync(
        Guid studentId,
        Guid lessonId)
    {
        var progress = await _context.StudentLessonProgresses
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.LessonId == lessonId);

        if (progress != null)
        {
            return progress;
        }

        progress = new StudentLessonProgress
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            LessonId = lessonId,
            Status = LessonStatus.Pending,
            IsCompleted = false
        };

        _context.StudentLessonProgresses.Add(progress);

        return progress;
    }

    /// <summary>
    /// Updates module progress for LessonService.
    /// </summary>
    private async Task UpdateModuleProgressAsync(Guid studentId, Guid lessonId)
    {
        var lesson = await _context.Lessons
            .FirstAsync(x => x.Id == lessonId);

        var totalLessons = await _context.Lessons
            .CountAsync(x => x.ModuleId == lesson.ModuleId);

        if (totalLessons == 0)
        {
            return;
        }

        var completedLessons = await _context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == studentId &&
                x.Lesson.ModuleId == lesson.ModuleId &&
                (x.IsCompleted || x.Status == LessonStatus.Completed))
            .CountAsync();

        var studentModule = await _context.StudentModules
            .FirstOrDefaultAsync(x =>
                x.StudentId == studentId &&
                x.ModuleId == lesson.ModuleId);

        if (studentModule == null)
        {
            return;
        }

        studentModule.ProgressPercentage =
            Math.Round((decimal)completedLessons * 100 / totalLessons, 2);

        if (completedLessons >= totalLessons)
        {
            studentModule.IsCompleted = true;
            studentModule.Status = ModuleStatus.Completed;
            studentModule.CompletedAt ??= DateTime.UtcNow;
        }
        else if (studentModule.Status == ModuleStatus.Locked)
        {
            studentModule.Status = ModuleStatus.Active;
        }
    }
}
