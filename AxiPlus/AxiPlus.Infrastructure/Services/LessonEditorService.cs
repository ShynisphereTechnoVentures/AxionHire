using System.Text.Json;
using AxiCore.Persistence;
using AxiPlus.Application.DTOs.LessonEditor;
using AxiPlus.Application.Interfaces;
using AxiPlus.Application.LessonEditor;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class LessonEditorService : ILessonEditorService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of LessonEditorService.
    /// </summary>
    public LessonEditorService(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
    }

    /// <summary>
    /// Retrieves lessons for LessonEditorService.
    /// </summary>
    public async Task<List<LessonEditorListDto>> GetLessonsAsync()
    {
        var lessons = await _context.Lessons
            .Include(x => x.Module)
                .ThenInclude(x => x.TrackModules)
                    .ThenInclude(x => x.Track)
            .OrderBy(x => x.Module.Order)
            .ThenBy(x => x.Order)
            .ThenBy(x => x.Title)
            .ToListAsync();

        return lessons
            .Select(lesson =>
            {
                var track = GetPrimaryTrack(lesson.Module);

                return new LessonEditorListDto
                {
                    Id = lesson.Id,
                    Program = track?.Level ?? string.Empty,
                    TrackId = track?.Id,
                    TrackName = track?.Name ?? string.Empty,
                    ModuleId = lesson.ModuleId,
                    ModuleTitle = lesson.Module.Title,
                    LessonTitle = lesson.Title,
                    LessonCode = lesson.LessonCode,
                    LessonType = lesson.LessonType,
                    Status = EffectiveStatus(lesson),
                    LastUpdatedAt = lesson.UpdatedAt == default
                        ? lesson.CreatedAt
                        : lesson.UpdatedAt,
                    VersionNumber = lesson.VersionNumber
                };
            })
            .ToList();
    }

    /// <summary>
    /// Retrieves lookups for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorLookupDto> GetLookupsAsync()
    {
        var tracks = await _context.Tracks
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
            .ThenBy(x => x.Name)
            .Select(x => new LessonEditorTrackOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                Program = x.Level,
                BatchPrefix = x.BatchPrefix
            })
            .ToListAsync();

        var modules = await _context.Modules
            .AsNoTracking()
            .Include(x => x.TrackModules)
                .ThenInclude(x => x.Track)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Title)
            .ToListAsync();

        return new LessonEditorLookupDto
        {
            Tracks = tracks,
            Modules = modules.Select(module =>
            {
                var track = GetPrimaryTrack(module);

                return new LessonEditorModuleOptionDto
                {
                    Id = module.Id,
                    TrackId = track?.Id,
                    Title = module.Title,
                    TrackName = track?.Name ?? string.Empty,
                    Program = track?.Level ?? string.Empty
                };
            }).ToList()
        };
    }

    /// <summary>
    /// Retrieves lesson for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> GetLessonAsync(Guid lessonId)
    {
        var lesson = await LoadLessonAsync(lessonId);
        return lesson == null ? null : await MapDetailAsync(lesson);
    }

    /// <summary>
    /// Creates lesson for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> CreateLessonAsync(
        SaveLessonEditorDto dto,
        Guid? updatedByUserId)
    {
        if (!await CanSaveAsync(dto))
        {
            return null;
        }

        var lesson = new Lesson
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow,
            VersionNumber = 1
        };

        ApplySaveDto(lesson, dto, updatedByUserId);
        lesson.LessonCode = await GenerateLessonCodeAsync(
            lesson.ModuleId,
            lesson.Order,
            lesson.Id);
        _context.Lessons.Add(lesson);
        await _context.SaveChangesAsync();

        await SaveVersionSnapshotAsync(lesson, updatedByUserId);
        await _context.SaveChangesAsync();

        return await GetLessonAsync(lesson.Id);
    }

    /// <summary>
    /// Updates lesson for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> UpdateLessonAsync(
        Guid lessonId,
        SaveLessonEditorDto dto,
        Guid? updatedByUserId)
    {
        if (!await CanSaveAsync(dto))
        {
            return null;
        }

        var lesson = await LoadLessonAsync(lessonId);
        if (lesson == null)
        {
            return null;
        }

        var wasPublished = EffectiveStatus(lesson) == "Published";
        if (wasPublished)
        {
            await SaveVersionSnapshotAsync(lesson, updatedByUserId);
            lesson.VersionNumber += 1;
            lesson.Status = "Draft";
            lesson.IsPublished = false;
            lesson.PublishedAt = null;
        }

        ApplySaveDto(lesson, dto, updatedByUserId);
        if (wasPublished && lesson.Status == "Published")
        {
            lesson.Status = "Draft";
            lesson.IsPublished = false;
            lesson.PublishedAt = null;
        }

        lesson.LessonCode = await GenerateLessonCodeAsync(
            lesson.ModuleId,
            lesson.Order,
            lesson.Id);
        await SaveVersionSnapshotAsync(lesson, updatedByUserId);
        await _context.SaveChangesAsync();

        return await GetLessonAsync(lesson.Id);
    }

    /// <summary>
    /// Performs the duplicate lesson operation for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> DuplicateLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId)
    {
        var source = await LoadLessonAsync(lessonId);
        if (source == null)
        {
            return null;
        }

        var duplicate = new Lesson
        {
            Id = Guid.NewGuid(),
            ModuleId = source.ModuleId,
            Title = $"{source.Title} Copy",
            Description = source.Description,
            Content = source.Content,
            LessonCode = string.Empty,
            LessonType = source.LessonType,
            Difficulty = source.Difficulty,
            EstimatedDurationMinutes = source.EstimatedDurationMinutes,
            ThumbnailUrl = source.ThumbnailUrl,
            Status = "Draft",
            LearningOutcomesJson = source.LearningOutcomesJson,
            ContentBlocksJson = source.ContentBlocksJson,
            CompletionRulesJson = source.CompletionRulesJson,
            VersionNumber = 1,
            Order = source.Order + 1,
            PracticeLink = source.PracticeLink,
            IsPublished = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            UpdateReason = "Duplicated from another lesson."
        };

        duplicate.LessonCode = await GenerateLessonCodeAsync(
            duplicate.ModuleId,
            duplicate.Order,
            duplicate.Id);
        _context.Lessons.Add(duplicate);
        await _context.SaveChangesAsync();

        await SaveVersionSnapshotAsync(duplicate, updatedByUserId);
        await _context.SaveChangesAsync();

        return await GetLessonAsync(duplicate.Id);
    }

    /// <summary>
    /// Publishes lesson for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> PublishLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId)
    {
        var lesson = await LoadLessonAsync(lessonId);
        if (lesson == null)
        {
            return null;
        }

        var blocks = Deserialize<List<LessonContentBlockDto>>(lesson.ContentBlocksJson);
        if (LessonBlockRegistry.ValidateLessonForPublishing(blocks).Count > 0)
        {
            return null;
        }

        lesson.Status = "Published";
        lesson.IsPublished = true;
        lesson.PublishedAt = DateTime.UtcNow;
        lesson.UpdatedAt = DateTime.UtcNow;

        await SaveVersionSnapshotAsync(lesson, updatedByUserId);
        await _context.SaveChangesAsync();

        return await GetLessonAsync(lesson.Id);
    }

    /// <summary>
    /// Performs the archive lesson operation for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> ArchiveLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId)
    {
        var lesson = await LoadLessonAsync(lessonId);
        if (lesson == null)
        {
            return null;
        }

        lesson.Status = "Archived";
        lesson.IsPublished = false;
        lesson.ArchivedAt = DateTime.UtcNow;
        lesson.UpdatedAt = DateTime.UtcNow;

        await SaveVersionSnapshotAsync(lesson, updatedByUserId);
        await _context.SaveChangesAsync();

        return await GetLessonAsync(lesson.Id);
    }

    /// <summary>
    /// Creates new version for LessonEditorService.
    /// </summary>
    public async Task<LessonEditorDetailDto?> CreateNewVersionAsync(
        Guid lessonId,
        CreateLessonVersionDto dto,
        Guid? updatedByUserId)
    {
        var lesson = await LoadLessonAsync(lessonId);
        if (lesson == null)
        {
            return null;
        }

        await SaveVersionSnapshotAsync(lesson, updatedByUserId);

        lesson.VersionNumber += 1;
        lesson.Status = "Draft";
        lesson.IsPublished = false;
        lesson.PublishedAt = null;
        lesson.UpdateReason = dto.ReasonForUpdate.Trim();
        lesson.UpdatedAt = DateTime.UtcNow;

        await SaveVersionSnapshotAsync(
            lesson,
            updatedByUserId,
            dto.ChangedSections.Trim());
        await _context.SaveChangesAsync();

        return await GetLessonAsync(lesson.Id);
    }

    /// <summary>
    /// Determines whether can save for LessonEditorService.
    /// </summary>
    private async Task<bool> CanSaveAsync(SaveLessonEditorDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) ||
            dto.ModuleId <= 0)
        {
            return false;
        }

        var moduleExists = await _context.Modules
            .AnyAsync(x => x.Id == dto.ModuleId && x.IsActive);

        if (!moduleExists)
        {
            return false;
        }

        return dto.Status != "Published" ||
            LessonBlockRegistry.ValidateLessonForPublishing(dto.Blocks).Count == 0;
    }

    /// <summary>
    /// Applies save dto for LessonEditorService.
    /// </summary>
    private void ApplySaveDto(
        Lesson lesson,
        SaveLessonEditorDto dto,
        Guid? updatedByUserId)
    {
        var blocks = NormalizeBlocks(dto.Blocks, updatedByUserId);
        var outcomes = dto.LearningOutcomes
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .ToList();
        var completionRules = dto.CompletionRules
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .ToList();

        lesson.ModuleId = dto.ModuleId;
        lesson.Title = dto.Title.Trim();
        lesson.Description = dto.Description.Trim();
        lesson.Order = dto.Order <= 0 ? 1 : dto.Order;
        lesson.LessonType = CleanChoice(dto.LessonType, "Theory");
        lesson.Difficulty = CleanChoice(dto.Difficulty, "Beginner");
        lesson.EstimatedDurationMinutes = dto.EstimatedDurationMinutes <= 0
            ? 60
            : dto.EstimatedDurationMinutes;
        lesson.ThumbnailUrl = dto.ThumbnailUrl.Trim();
        lesson.Status = CleanChoice(dto.Status, "Draft");
        lesson.PracticeLink = dto.PracticeLink.Trim();
        lesson.LearningOutcomesJson = Serialize(outcomes);
        lesson.ContentBlocksJson = Serialize(blocks);
        lesson.CompletionRulesJson = Serialize(completionRules);
        lesson.Content = BuildPlainTextContent(blocks);
        lesson.IsPublished = lesson.Status == "Published";
        lesson.UpdateReason = dto.UpdateReason.Trim();
        lesson.UpdatedAt = DateTime.UtcNow;

        if (lesson.IsPublished)
        {
            lesson.PublishedAt ??= DateTime.UtcNow;
        }
        else if (lesson.Status == "Archived")
        {
            lesson.ArchivedAt ??= DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Saves version snapshot for LessonEditorService.
    /// </summary>
    private async Task SaveVersionSnapshotAsync(
        Lesson lesson,
        Guid? updatedByUserId,
        string changedSections = "")
    {
        var snapshot = BuildSnapshotJson(lesson);
        var version = await _context.LessonVersions
            .FirstOrDefaultAsync(x =>
                x.LessonId == lesson.Id &&
                x.VersionNumber == lesson.VersionNumber);

        if (version == null)
        {
            version = new LessonVersion
            {
                LessonId = lesson.Id,
                VersionNumber = lesson.VersionNumber
            };
            _context.LessonVersions.Add(version);
        }

        version.Status = lesson.Status;
        version.SnapshotJson = snapshot;
        version.UpdatedByUserId = updatedByUserId;
        version.UpdatedAt = DateTime.UtcNow;
        version.ReasonForUpdate = lesson.UpdateReason;
        version.ChangedSections = changedSections;
        version.PublishedAt = lesson.Status == "Published"
            ? DateTime.UtcNow
            : version.PublishedAt;
    }

    /// <summary>
    /// Loads lesson for LessonEditorService.
    /// </summary>
    private async Task<Lesson?> LoadLessonAsync(Guid lessonId)
    {
        return await _context.Lessons
            .Include(x => x.Module)
                .ThenInclude(x => x.TrackModules)
                    .ThenInclude(x => x.Track)
            .Include(x => x.Versions)
            .FirstOrDefaultAsync(x => x.Id == lessonId);
    }

    /// <summary>
    /// Maps detail for LessonEditorService.
    /// </summary>
    private async Task<LessonEditorDetailDto> MapDetailAsync(Lesson lesson)
    {
        var track = GetPrimaryTrack(lesson.Module);
        var versions = lesson.Versions
            .OrderByDescending(x => x.VersionNumber)
            .ToList();
        var names = await GetUserNamesAsync(versions
            .SelectMany(x => new[] { x.UpdatedByUserId, x.ReviewerUserId })
            .Where(x => x.HasValue)
            .Select(x => x!.Value));

        return new LessonEditorDetailDto
        {
            Id = lesson.Id,
            ModuleId = lesson.ModuleId,
            TrackId = track?.Id,
            Title = lesson.Title,
            Description = lesson.Description,
            LessonCode = lesson.LessonCode,
            Order = lesson.Order,
            LessonType = lesson.LessonType,
            Difficulty = lesson.Difficulty,
            EstimatedDurationMinutes = lesson.EstimatedDurationMinutes,
            ThumbnailUrl = lesson.ThumbnailUrl,
            Status = EffectiveStatus(lesson),
            PracticeLink = lesson.PracticeLink,
            LearningOutcomes = Deserialize<List<string>>(lesson.LearningOutcomesJson),
            Blocks = Deserialize<List<LessonContentBlockDto>>(lesson.ContentBlocksJson),
            CompletionRules = Deserialize<List<string>>(lesson.CompletionRulesJson),
            VersionNumber = lesson.VersionNumber,
            UpdateReason = lesson.UpdateReason,
            CreatedAt = lesson.CreatedAt,
            UpdatedAt = lesson.UpdatedAt == default ? lesson.CreatedAt : lesson.UpdatedAt,
            PublishedAt = lesson.PublishedAt,
            Versions = versions.Select(version => new LessonVersionDto
            {
                Id = version.Id,
                VersionNumber = version.VersionNumber,
                Status = version.Status,
                UpdatedByUserId = version.UpdatedByUserId,
                UpdatedByName = version.UpdatedByUserId.HasValue &&
                    names.TryGetValue(version.UpdatedByUserId.Value, out var updatedBy)
                        ? updatedBy
                        : string.Empty,
                UpdatedAt = version.UpdatedAt,
                ReviewerUserId = version.ReviewerUserId,
                ReviewerName = version.ReviewerUserId.HasValue &&
                    names.TryGetValue(version.ReviewerUserId.Value, out var reviewer)
                        ? reviewer
                        : string.Empty,
                ReasonForUpdate = version.ReasonForUpdate,
                ChangedSections = version.ChangedSections,
                PublishedAt = version.PublishedAt
            }).ToList()
        };
    }

    /// <summary>
    /// Retrieves user names for LessonEditorService.
    /// </summary>
    private async Task<Dictionary<Guid, string>> GetUserNamesAsync(IEnumerable<Guid> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await _axiCoreContext.Users
            .Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FullName);
    }

    /// <summary>
    /// Retrieves primary track for LessonEditorService.
    /// </summary>
    private static Track? GetPrimaryTrack(Module module)
    {
        return module.TrackModules
            .Select(x => x.Track)
            .Where(x => x != null)
            .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
            .ThenBy(x => x.Name)
            .FirstOrDefault();
    }

    /// <summary>
    /// Generates lesson code for LessonEditorService.
    /// </summary>
    private async Task<string> GenerateLessonCodeAsync(
        int moduleId,
        int order,
        Guid lessonId)
    {
        var module = await _context.Modules
            .AsNoTracking()
            .Include(x => x.TrackModules)
                .ThenInclude(x => x.Track)
            .FirstOrDefaultAsync(x => x.Id == moduleId);

        var track = module == null ? null : GetPrimaryTrack(module);
        var trackToken = BuildTrackToken(track);
        var moduleToken = BuildModuleToken(module?.Title ?? string.Empty);
        var normalizedOrder = order <= 0 ? 1 : order;
        var baseCode = $"{trackToken}-{moduleToken}-{normalizedOrder:00}".ToUpperInvariant();
        var candidate = baseCode;
        var suffix = 2;

        while (await _context.Lessons.AnyAsync(x =>
            x.Id != lessonId &&
            x.LessonCode == candidate))
        {
            candidate = $"{baseCode}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    /// <summary>
    /// Builds track token for LessonEditorService.
    /// </summary>
    private static string BuildTrackToken(Track? track)
    {
        var batchPrefix = track?.BatchPrefix?.Trim().TrimEnd('-') ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(batchPrefix))
        {
            return BuildCompactToken(batchPrefix, "TRK", 6);
        }

        return BuildAcronymToken(track?.Name ?? string.Empty, "TRK", 4);
    }

    /// <summary>
    /// Builds module token for LessonEditorService.
    /// </summary>
    private static string BuildModuleToken(string title)
    {
        return BuildAcronymToken(title, "LES", 4);
    }

    /// <summary>
    /// Builds acronym token for LessonEditorService.
    /// </summary>
    private static string BuildAcronymToken(
        string value,
        string fallback,
        int maxLength)
    {
        var words = value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.FirstOrDefault(char.IsLetterOrDigit))
            .Where(ch => ch != default)
            .ToArray();

        if (words.Length > 1)
        {
            return new string(words)
                .ToUpperInvariant()
                .Substring(0, Math.Min(maxLength, words.Length));
        }

        return BuildCompactToken(value, fallback, maxLength);
    }

    /// <summary>
    /// Builds compact token for LessonEditorService.
    /// </summary>
    private static string BuildCompactToken(
        string value,
        string fallback,
        int maxLength)
    {
        var token = new string(value
            .Where(char.IsLetterOrDigit)
            .Take(maxLength)
            .ToArray())
            .ToUpperInvariant();

        return string.IsNullOrWhiteSpace(token)
            ? fallback
            : token;
    }

    /// <summary>
    /// Normalizes blocks for LessonEditorService.
    /// </summary>
    private static List<LessonContentBlockDto> NormalizeBlocks(
        List<LessonContentBlockDto> blocks,
        Guid? updatedByUserId)
    {
        var order = 1;

        return blocks
            .Where(x => !string.IsNullOrWhiteSpace(x.Type))
            .Select(block =>
            {
                block.Type = LessonBlockRegistry.NormalizeType(block.Type);
                var definition = LessonBlockRegistry.GetDefinition(block.Type);
                block.Id = string.IsNullOrWhiteSpace(block.Id)
                    ? Guid.NewGuid().ToString("N")
                    : block.Id;
                block.Type = CleanChoice(block.Type, definition.Type);
                block.Order = order++;
                block.Title = block.Title.Trim();
                block.InternalLabel = string.IsNullOrWhiteSpace(block.InternalLabel)
                    ? block.Title
                    : block.InternalLabel.Trim();
                block.Content = block.Content.Trim();
                block.Language = CleanChoice(block.Language, "English");
                block.AvailabilityRule = CleanChoice(block.AvailabilityRule, "Immediately");
                block.CompletionRule = CleanChoice(
                    block.CompletionRule,
                    block.IsRequired ? definition.DefaultCompletionRule : string.Empty);
                block.AssistantMentorNotes = block.AssistantMentorNotes.Trim();
                block.Status = CleanChoice(block.Status, "Draft");
                block.Version = block.Version <= 0 ? 1 : block.Version;
                block.CreatedAt = block.CreatedAt == default ? DateTime.UtcNow : block.CreatedAt;
                block.CreatedByUserId ??= updatedByUserId;
                block.UpdatedAt = DateTime.UtcNow;
                block.UpdatedByUserId = updatedByUserId;
                block.HeadingLevel = CleanChoice(block.HeadingLevel, "H2");
                if (block.Type == "Heading" &&
                    string.IsNullOrWhiteSpace(block.Subtitle) &&
                    !string.IsNullOrWhiteSpace(block.Content))
                {
                    block.Subtitle = block.Content.Trim();
                    block.Content = string.Empty;
                }

                block.Subtitle = block.Subtitle.Trim();
                block.SectionNumbering = CleanChoice(block.SectionNumbering, "None");
                block.AnchorId = string.IsNullOrWhiteSpace(block.AnchorId)
                    ? BuildAnchorId(block.Title, block.Order)
                    : BuildAnchorId(block.AnchorId, block.Order);
                block.ShowDivider = block.Type != "Heading" || block.ShowDivider;
                block.SourceType = CleanChoice(block.SourceType, "URL");
                block.MediaUrl = block.MediaUrl.Trim();
                block.Caption = block.Caption.Trim();
                block.AltText = block.AltText.Trim();
                block.Alignment = CleanChoice(block.Alignment, "Full");
                block.DisplaySize = CleanChoice(block.DisplaySize, "Medium");
                block.ExpectedOutput = block.ExpectedOutput.Trim();
                block.AxiForgePracticeLink = block.AxiForgePracticeLink.Trim();
                block.Objective = block.Objective.Trim();
                block.Prerequisites = block.Prerequisites.Trim();
                block.RequiredTools = block.RequiredTools.Trim();
                block.CalloutType = CleanChoice(block.CalloutType, "Information");
                block.ProgrammingLanguage = CleanChoice(block.ProgrammingLanguage, "Plain text");
                block.AssessmentPurpose = CleanChoice(block.AssessmentPurpose, "Knowledge Check");
                block.QuestionType = CleanChoice(block.QuestionType, "Multiple Choice");
                block.SubmissionType = CleanChoice(block.SubmissionType, "Text");
                block.GroupMode = CleanChoice(block.GroupMode, "Individual");
                block.AiUsagePolicy = block.AiUsagePolicy.Trim();
                block.ResultReleaseRule = CleanChoice(block.ResultReleaseRule, "Immediate");
                block.PassingPercentage = block.PassingPercentage <= 0
                    ? 70
                    : block.PassingPercentage;
                block.MaxAttempts = block.MaxAttempts <= 0 ? 1 : block.MaxAttempts;
                block.MinimumCompletionPercentage = block.MinimumCompletionPercentage <= 0
                    ? 80
                    : block.MinimumCompletionPercentage;
                block.Rubric = block.Rubric.Trim();
                block.SettingsJson = block.SettingsJson.Trim();
                NormalizeTable(block);
                NormalizeSteps(block);
                NormalizeRubricRows(block);
                return block;
            })
            .Where(x => LessonBlockRegistry.IsAllowed(x.Type))
            .ToList();
    }

    /// <summary>
    /// Normalizes table for LessonEditorService.
    /// </summary>
    private static void NormalizeTable(LessonContentBlockDto block)
    {
        block.TableColumns = (block.TableColumns ?? [])
            .Select(x => x.Trim())
            .ToList();

        block.TableRows = (block.TableRows ?? [])
            .Where(x => x != null)
            .Select(row => new LessonTableRowDto
            {
                Cells = (row.Cells ?? [])
                    .Select(cell => cell.Trim())
                    .ToList()
            })
            .ToList();

        var minimumColumns = block.TableRows.Count > 0
            ? block.TableRows.Max(x => x.Cells.Count)
            : 0;

        var columnCount = Math.Max(block.TableColumns.Count, minimumColumns);
        for (var i = block.TableColumns.Count; i < columnCount; i++)
        {
            block.TableColumns.Add($"Column {i + 1}");
        }

        foreach (var row in block.TableRows)
        {
            while (row.Cells.Count < columnCount)
            {
                row.Cells.Add(string.Empty);
            }
        }

        block.TableRowCount = Math.Max(block.TableRowCount, block.TableRows.Count);
        block.TableColumnCount = Math.Max(block.TableColumnCount, block.TableColumns.Count);
    }

    /// <summary>
    /// Normalizes steps for LessonEditorService.
    /// </summary>
    private static void NormalizeSteps(LessonContentBlockDto block)
    {
        block.Steps = (block.Steps ?? [])
            .Where(x => x != null)
            .Select(step => new LessonStepItemDto
            {
                Title = step.Title.Trim(),
                Instructions = step.Instructions.Trim(),
                ExpectedResult = step.ExpectedResult.Trim()
            })
            .Where(step =>
                !string.IsNullOrWhiteSpace(step.Title) ||
                !string.IsNullOrWhiteSpace(step.Instructions) ||
                !string.IsNullOrWhiteSpace(step.ExpectedResult))
            .ToList();
    }

    /// <summary>
    /// Normalizes rubric rows for LessonEditorService.
    /// </summary>
    private static void NormalizeRubricRows(LessonContentBlockDto block)
    {
        block.RubricRows = (block.RubricRows ?? [])
            .Where(x => x != null)
            .Select(row => new LessonRubricRowDto
            {
                Criterion = row.Criterion.Trim(),
                Marks = Math.Max(0, row.Marks)
            })
            .Where(row => !string.IsNullOrWhiteSpace(row.Criterion) || row.Marks > 0)
            .ToList();
    }

    /// <summary>
    /// Builds anchor id for LessonEditorService.
    /// </summary>
    private static string BuildAnchorId(string value, int order)
    {
        var token = new string(value
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray())
            .Trim('-');

        while (token.Contains("--", StringComparison.Ordinal))
        {
            token = token.Replace("--", "-", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(token)
            ? $"block-{order}"
            : token;
    }

    /// <summary>
    /// Builds plain text content for LessonEditorService.
    /// </summary>
    private static string BuildPlainTextContent(List<LessonContentBlockDto> blocks)
    {
        return string.Join(
            Environment.NewLine + Environment.NewLine,
            blocks
                .Where(x => !x.IsHidden)
                .Select(BuildBlockPlainText));
    }

    /// <summary>
    /// Builds block plain text for LessonEditorService.
    /// </summary>
    private static string BuildBlockPlainText(LessonContentBlockDto block)
    {
        var parts = new List<string>
        {
            block.Title,
            block.Subtitle,
            block.Objective,
            block.Content,
            block.Prerequisites,
            block.RequiredTools
        };

        parts.AddRange(block.Steps.Select((step, index) =>
            $"Step {index + 1}: {step.Title}{Environment.NewLine}{step.Instructions}{Environment.NewLine}{step.ExpectedResult}"));

        if (block.TableColumns.Count > 0 || block.TableRows.Count > 0)
        {
            parts.Add(string.Join(" | ", block.TableColumns));
            parts.AddRange(block.TableRows.Select(row => string.Join(" | ", row.Cells)));
        }

        parts.Add(block.ExpectedOutput);
        parts.Add(block.Rubric);
        parts.AddRange(block.RubricRows.Select(row => $"{row.Criterion}: {row.Marks}"));

        return string.Join(
            Environment.NewLine,
            parts.Where(value => !string.IsNullOrWhiteSpace(value)));
    }

    /// <summary>
    /// Builds snapshot json for LessonEditorService.
    /// </summary>
    private static string BuildSnapshotJson(Lesson lesson)
    {
        return Serialize(new
        {
            lesson.Title,
            lesson.Description,
            lesson.LessonCode,
            lesson.ModuleId,
            lesson.Order,
            lesson.LessonType,
            lesson.Difficulty,
            lesson.EstimatedDurationMinutes,
            lesson.ThumbnailUrl,
            lesson.Status,
            lesson.PracticeLink,
            lesson.LearningOutcomesJson,
            lesson.ContentBlocksJson,
            lesson.CompletionRulesJson,
            lesson.VersionNumber,
            lesson.UpdateReason,
            lesson.UpdatedAt
        });
    }

    /// <summary>
    /// Performs the effective status operation for LessonEditorService.
    /// </summary>
    private static string EffectiveStatus(Lesson lesson)
    {
        if (!string.IsNullOrWhiteSpace(lesson.Status))
        {
            return lesson.Status;
        }

        return lesson.IsPublished ? "Published" : "Draft";
    }

    /// <summary>
    /// Performs the clean choice operation for LessonEditorService.
    /// </summary>
    private static string CleanChoice(string value, string fallback)
    {
        return string.IsNullOrWhiteSpace(value)
            ? fallback
            : value.Trim();
    }

    /// <summary>
    /// Performs the serialize operation for LessonEditorService.
    /// </summary>
    private static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(value, JsonOptions);

    /// <summary>
    /// Performs the deserialize operation for LessonEditorService.
    /// </summary>
    private static T Deserialize<T>(string json)
        where T : new()
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }
}
