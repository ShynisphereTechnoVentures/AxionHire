using AxiPlus.Application.DTOs.MentorPortal;
using AxiPlus.Application.Interfaces;
using AxiCore.Persistence;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class MentorPortalService : IMentorPortalService
{
    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of MentorPortalService.
    /// </summary>
    public MentorPortalService(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
    }

    /// <summary>
    /// Retrieves dashboard for MentorPortalService.
    /// </summary>
    public async Task<MentorDashboardDto?> GetDashboardAsync(Guid mentorUserId)
    {
        var mentor = await _axiCoreContext.Users
            .FirstOrDefaultAsync(x => x.Id == mentorUserId);

        if (mentor == null || !mentor.IsActive)
        {
            return null;
        }

        var roleName = await GetPrimaryRoleNameAsync(mentor.Id);

        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);
        var lessonIds = await GetMentorLessonIdsAsync(mentorUserId);
        var now = DateTime.UtcNow;

        var studentCount = await _context.Students
            .CountAsync(x =>
                x.BatchId.HasValue &&
                batchIds.Contains(x.BatchId.Value));

        var upcomingClasses = await _context.LessonLiveClasses
            .Where(x =>
                lessonIds.Contains(x.LessonId) &&
                !x.IsCompleted &&
                x.ScheduledAt >= now)
            .CountAsync();

        var pendingSubmissions = await _context.AssignmentSubmissions
            .CountAsync(x =>
                batchIds.Contains(x.Assignment.BatchId) &&
                x.Status == AssignmentSubmissionStatus.Submitted);

        var openTickets = await _context.SupportTickets
            .CountAsync(x =>
                x.Student.BatchId.HasValue &&
                batchIds.Contains(x.Student.BatchId.Value) &&
                x.Status != SupportTicketStatus.Resolved);

        var sessions = await _context.Sessions
            .CountAsync(x => batchIds.Contains(x.BatchId));

        return new MentorDashboardDto
        {
            MentorName = mentor.FullName,
            Role = roleName,
            AssignedBatchCount = batchIds.Count,
            StudentCount = studentCount,
            UpcomingClassCount = upcomingClasses,
            PendingSubmissionCount = pendingSubmissions,
            OpenSupportTicketCount = openTickets,
            AttendanceSessionCount = sessions
        };
    }

    /// <summary>
    /// Retrieves batches for MentorPortalService.
    /// </summary>
    public async Task<List<MentorBatchDto>> GetBatchesAsync(Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var batches = await _context.Batches
            .Include(x => x.Track)
            .Where(x => batchIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync();

        var result = new List<MentorBatchDto>();

        foreach (var batch in batches)
        {
            var studentIds = await _context.Students
                .Where(x => x.BatchId == batch.Id)
                .Select(x => x.Id)
                .ToListAsync();

            var averageProgress = studentIds.Count == 0
                ? 0
                : await _context.StudentModules
                    .Where(x => studentIds.Contains(x.StudentId))
                    .AverageAsync(x => (decimal?)x.ProgressPercentage) ?? 0;

            var attendance = await GetAttendancePercentageAsync(studentIds);

            result.Add(new MentorBatchDto
            {
                BatchId = batch.Id,
                Name = batch.Name,
                TrackName = batch.Track.Name,
                Level = batch.Level,
                CurrentStrength = studentIds.Count,
                Capacity = batch.Capacity,
                AverageProgressPercentage = Math.Round(averageProgress, 2),
                AttendancePercentage = attendance
            });
        }

        return result;
    }

    /// <summary>
    /// Retrieves students for MentorPortalService.
    /// </summary>
    public async Task<List<MentorStudentDto>> GetStudentsAsync(Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var students = await _context.Students
            .Include(x => x.Batch)
            .Include(x => x.Track)
            .Where(x =>
                x.BatchId.HasValue &&
                batchIds.Contains(x.BatchId.Value))
            .OrderBy(x => x.Batch!.Name)
            .ThenBy(x => x.FullName)
            .ToListAsync();

        var totalLessons = await _context.Lessons.CountAsync();
        var result = new List<MentorStudentDto>();

        foreach (var student in students)
        {
            var attendance = await GetAttendancePercentageAsync(
                new List<Guid> { student.Id });

            var progress = await _context.StudentModules
                .Where(x => x.StudentId == student.Id)
                .AverageAsync(x => (decimal?)x.ProgressPercentage) ?? 0;

            var completedLessons = await _context.StudentLessonProgresses
                .CountAsync(x =>
                    x.StudentId == student.Id &&
                    x.IsCompleted);

            var pendingAssignments = await _context.Assignments
                .Where(x =>
                    x.BatchId == student.BatchId &&
                    x.IsPublished)
                .CountAsync(x =>
                    !_context.AssignmentSubmissions.Any(s =>
                        s.AssignmentId == x.Id &&
                        s.StudentId == student.Id &&
                        s.Status == AssignmentSubmissionStatus.Reviewed));

            result.Add(new MentorStudentDto
            {
                StudentId = student.Id,
                UserId = student.UserId,
                BatchId = student.BatchId.GetValueOrDefault(),
                FullName = student.FullName,
                Email = student.Email,
                BatchName = student.Batch?.Name ?? "Pending",
                TrackName = student.Track.Name,
                AttendancePercentage = attendance,
                ProgressPercentage = Math.Round(progress, 2),
                PendingAssignments = pendingAssignments,
                CompletedLessons = completedLessons,
                TotalLessons = totalLessons
            });
        }

        return result;
    }

    /// <summary>
    /// Retrieves lesson options for MentorPortalService.
    /// </summary>
    public async Task<List<MentorLessonOptionDto>> GetLessonOptionsAsync(
        Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var trackIds = await _context.Batches
            .Where(x => batchIds.Contains(x.Id))
            .Select(x => x.TrackId)
            .Distinct()
            .ToListAsync();

        var moduleIds = await _context.TrackModules
            .Where(x => trackIds.Contains(x.TrackId))
            .Select(x => x.ModuleId)
            .Distinct()
            .ToListAsync();

        return await _context.Lessons
            .Include(x => x.Module)
            .Where(x => moduleIds.Contains(x.ModuleId))
            .OrderBy(x => x.Module.Order)
            .ThenBy(x => x.Order)
            .Select(x => new MentorLessonOptionDto
            {
                LessonId = x.Id,
                ModuleId = x.ModuleId,
                ModuleTitle = x.Module.Title,
                LessonTitle = x.Title
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves track options for MentorPortalService.
    /// </summary>
    public async Task<List<MentorTrackOptionDto>> GetTrackOptionsAsync(Guid mentorUserId)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId))
        {
            return new List<MentorTrackOptionDto>();
        }

        return await _context.Tracks
            .Include(x => x.TrackModules)
                .ThenInclude(x => x.Module)
                    .ThenInclude(x => x.Lessons)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
            .ThenBy(x => x.Name)
            .Select(x => new MentorTrackOptionDto
            {
                TrackId = x.Id,
                TrackName = x.Name,
                Level = x.Level,
                Priority = x.Priority,
                TargetJobRoles = x.TargetJobRoles,
                CourseDuration = x.CourseDuration,
                IsActive = x.IsActive,
                ModuleCount = x.TrackModules.Count,
                LessonCount = x.TrackModules.Sum(tm => tm.Module.Lessons.Count)
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves module options for MentorPortalService.
    /// </summary>
    public async Task<List<MentorModuleOptionDto>> GetModuleOptionsAsync(Guid mentorUserId)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId))
        {
            return new List<MentorModuleOptionDto>();
        }

        return await _context.Modules
            .Include(x => x.Lessons)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Order)
            .ThenBy(x => x.Title)
            .Select(x => new MentorModuleOptionDto
            {
                ModuleId = x.Id,
                Title = x.Title,
                Description = x.Description,
                Order = x.Order,
                IsPublished = x.IsPublished,
                LessonCount = x.Lessons.Count
            })
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves curriculum for MentorPortalService.
    /// </summary>
    public async Task<List<MentorCurriculumTrackDto>> GetCurriculumAsync(Guid mentorUserId)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId))
        {
            return new List<MentorCurriculumTrackDto>();
        }

        var tracks = await _context.Tracks
            .Include(x => x.TrackModules)
                .ThenInclude(x => x.Module)
                    .ThenInclude(x => x.Lessons)
            .Where(x => x.IsActive)
            .OrderBy(x => x.Priority == 0 ? int.MaxValue : x.Priority)
            .ThenBy(x => x.Name)
            .ToListAsync();

        var moduleIds = tracks
            .SelectMany(x => x.TrackModules)
            .Select(x => x.ModuleId)
            .Distinct()
            .ToList();

        var moduleTrackRows = await _context.TrackModules
            .Include(x => x.Track)
            .Where(x => moduleIds.Contains(x.ModuleId))
            .Select(x => new
            {
                x.ModuleId,
                TrackName = x.Track.Name
            })
            .ToListAsync();

        var moduleTrackNames = moduleTrackRows
            .GroupBy(x => x.ModuleId)
            .ToDictionary(
                x => x.Key,
                x => x
                    .OrderBy(row => row.TrackName)
                    .Select(row => row.TrackName)
                    .ToList());

        return tracks.Select(track =>
       {
           var modules = track.TrackModules
               .OrderBy(x => x.Order)
               .ThenBy(x => x.Module.Order)
               .Select(trackModule => MapCurriculumModule(
                   trackModule.Module,
                   trackModule.Order,
                   moduleTrackNames.TryGetValue(trackModule.ModuleId, out var names)
                       ? names
                       : new List<string>()))
               .ToList();

           return new MentorCurriculumTrackDto
           {
               TrackId = track.Id,
               TrackName = track.Name,
               Level = track.Level,
               Priority = track.Priority,
               TargetJobRoles = track.TargetJobRoles,
               CourseDuration = track.CourseDuration,
               IsActive = track.IsActive,
               ModuleCount = modules.Count,
               LessonCount = modules.Sum(x => x.LessonCount),
               Modules = modules
           };
       }).ToList();
    }

    /// <summary>
    /// Creates curriculum track for MentorPortalService.
    /// </summary>
    public async Task<MentorTrackOptionDto?> CreateCurriculumTrackAsync(
        Guid mentorUserId,
        CreateMentorCurriculumTrackDto dto)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId) ||
            string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Level) ||
            string.IsNullOrWhiteSpace(dto.BatchPrefix))
        {
            return null;
        }

        var name = dto.Name.Trim();

        if (await _context.Tracks.AnyAsync(x => x.Name.ToLower() == name.ToLower()))
        {
            return null;
        }

        var track = new Track
        {
            Name = name,
            Level = dto.Level.Trim(),
            Priority = dto.Priority,
            TargetJobRoles = dto.TargetJobRoles?.Trim() ?? string.Empty,
            CourseDuration = dto.CourseDuration?.Trim() ?? string.Empty,
            BatchPrefix = dto.BatchPrefix.Trim().ToUpperInvariant(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tracks.Add(track);
        await _context.SaveChangesAsync();

        return new MentorTrackOptionDto
        {
            TrackId = track.Id,
            TrackName = track.Name,
            Level = track.Level,
            Priority = track.Priority,
            TargetJobRoles = track.TargetJobRoles,
            CourseDuration = track.CourseDuration,
            IsActive = track.IsActive,
            ModuleCount = 0,
            LessonCount = 0
        };
    }

    /// <summary>
    /// Creates curriculum module for MentorPortalService.
    /// </summary>
    public async Task<MentorCurriculumModuleDto?> CreateCurriculumModuleAsync(
        Guid mentorUserId,
        CreateMentorCurriculumModuleDto dto)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId) ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return null;
        }

        var track = await _context.Tracks
            .FirstOrDefaultAsync(x => x.Id == dto.TrackId && x.IsActive);

        if (track == null)
        {
            return null;
        }

        var normalizedTitle = dto.Title.Trim().ToLowerInvariant();
        var module = await _context.Modules
            .FirstOrDefaultAsync(x => x.Title.ToLower() == normalizedTitle);

        if (module == null)
        {
            module = new Module
            {
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim() ?? string.Empty,
                IsPublished = dto.IsPublished,
                IsActive = true,
                Order = dto.Order > 0
                    ? dto.Order
                    : await GetNextModuleOrderAsync(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Modules.Add(module);
            await _context.SaveChangesAsync();
        }
        else
        {
            module.Description = string.IsNullOrWhiteSpace(dto.Description)
                ? module.Description
                : dto.Description.Trim();
            module.IsPublished = dto.IsPublished;
            module.IsActive = true;
            module.Order = module.Order == 0
                ? dto.Order
                : module.Order;
        }

        var order = dto.Order > 0
            ? dto.Order
            : await GetNextTrackModuleOrderAsync(track.Id);

        await EnsureModuleTrackLinkAsync(track.Id, module.Id, order);
        await EnsureStudentModulesForTrackModuleAsync(track.Id, module.Id, order);
        await _context.SaveChangesAsync();

        return await GetCurriculumModuleAsync(module.Id, order);
    }

    /// <summary>
    /// Creates curriculum lesson for MentorPortalService.
    /// </summary>
    public async Task<MentorCurriculumLessonDto?> CreateCurriculumLessonAsync(
        Guid mentorUserId,
        CreateMentorCurriculumLessonDto dto)
    {
        if (!await CanAuthorCurriculumAsync(mentorUserId) ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return null;
        }

        var module = await _context.Modules
            .FirstOrDefaultAsync(x => x.Id == dto.ModuleId && x.IsActive);

        if (module == null)
        {
            return null;
        }

        var lesson = new Lesson
        {
            Id = Guid.NewGuid(),
            ModuleId = module.Id,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Content = dto.Content?.Trim() ?? string.Empty,
            Order = dto.Order > 0
                ? dto.Order
                : await GetNextLessonOrderAsync(module.Id),
            PracticeLink = dto.PracticeLink?.Trim() ?? string.Empty,
            IsPublished = dto.IsPublished,
            CreatedAt = DateTime.UtcNow
        };

        _context.Lessons.Add(lesson);
        await EnsureLessonProgressForAssignedStudentsAsync(module.Id, lesson.Id);
        await _context.SaveChangesAsync();

        return MapCurriculumLesson(lesson);
    }

    /// <summary>
    /// Retrieves live classes for MentorPortalService.
    /// </summary>
    public async Task<List<MentorLiveClassDto>> GetLiveClassesAsync(
        Guid mentorUserId)
    {
        var lessonIds = await GetMentorLessonIdsAsync(mentorUserId);

        return await _context.LessonLiveClasses
            .Include(x => x.Lesson)
                .ThenInclude(x => x.Module)
            .Where(x => lessonIds.Contains(x.LessonId))
            .OrderByDescending(x => x.ScheduledAt)
            .Select(x => new MentorLiveClassDto
            {
                Id = x.Id,
                LessonId = x.LessonId,
                LessonTitle = x.Lesson.Title,
                ModuleTitle = x.Lesson.Module.Title,
                ScheduledAt = x.ScheduledAt,
                MeetingLink = x.MeetingLink,
                RecordingLink = x.RecordingLink,
                IsCompleted = x.IsCompleted
            })
            .ToListAsync();
    }

    /// <summary>
    /// Creates live class for MentorPortalService.
    /// </summary>
    public async Task<MentorLiveClassDto?> CreateLiveClassAsync(
        Guid mentorUserId,
        CreateMentorLiveClassDto dto)
    {
        var lessonIds = await GetMentorLessonIdsAsync(mentorUserId);

        if (!lessonIds.Contains(dto.LessonId))
        {
            return null;
        }

        var liveClass = new LessonLiveClass
        {
            Id = Guid.NewGuid(),
            LessonId = dto.LessonId,
            ScheduledAt = DateTime.SpecifyKind(dto.ScheduledAt, DateTimeKind.Utc),
            MeetingLink = dto.MeetingLink.Trim(),
            RecordingLink = dto.RecordingLink.Trim(),
            IsCompleted = false
        };

        _context.LessonLiveClasses.Add(liveClass);

        await _context.SaveChangesAsync();

        return (await GetLiveClassesAsync(mentorUserId))
            .FirstOrDefault(x => x.Id == liveClass.Id);
    }

    /// <summary>
    /// Deletes live class for MentorPortalService.
    /// </summary>
    public async Task<bool> DeleteLiveClassAsync(
        Guid mentorUserId,
        Guid liveClassId)
    {
        var lessonIds = await GetMentorLessonIdsAsync(mentorUserId);

        var liveClass = await _context.LessonLiveClasses
            .FirstOrDefaultAsync(x =>
                x.Id == liveClassId &&
                lessonIds.Contains(x.LessonId));

        if (liveClass == null)
        {
            return false;
        }

        _context.LessonLiveClasses.Remove(liveClass);

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Retrieves assignments for MentorPortalService.
    /// </summary>
    public async Task<List<MentorAssignmentDto>> GetAssignmentsAsync(
        Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var assignments = await _context.Assignments
            .Include(x => x.Batch)
            .Include(x => x.Lesson)
                .ThenInclude(x => x!.Module)
            .Include(x => x.Submissions)
            .Where(x => batchIds.Contains(x.BatchId))
            .OrderByDescending(x => x.DueAt)
            .ToListAsync();

        var creatorNames = await GetUserNamesAsync(
            assignments
                .Select(x => x.CreatedByUserId)
                .Where(x => x.HasValue)
                .Select(x => x!.Value));

        return assignments.Select(x => new MentorAssignmentDto
        {
            AssignmentId = x.Id,
            BatchId = x.BatchId,
            BatchName = x.Batch.Name,
            LessonId = x.LessonId,
            LessonTitle = x.Lesson != null ? x.Lesson.Title : "General",
            ModuleTitle = x.Lesson != null ? x.Lesson.Module.Title : "General",
            Title = x.Title,
            Description = x.Description,
            DueAt = x.DueAt,
            IsPublished = x.IsPublished,
            IsOverdue = x.DueAt < DateTime.UtcNow,
            CreatedByName = x.CreatedByUserId.HasValue &&
                creatorNames.TryGetValue(x.CreatedByUserId.Value, out var creatorName)
                    ? creatorName
                    : "System",
            SourceRole = x.SourceRole,
            SubmissionCount = x.Submissions.Count,
            PendingReviewCount = x.Submissions.Count(s =>
                s.Status == AssignmentSubmissionStatus.Submitted)
        }).ToList();
    }

    /// <summary>
    /// Creates assignment for MentorPortalService.
    /// </summary>
    public async Task<MentorAssignmentDto?> CreateAssignmentAsync(
        Guid mentorUserId,
        CreateMentorAssignmentDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        if (!batchIds.Contains(dto.BatchId))
        {
            return null;
        }

        if (dto.LessonId.HasValue)
        {
            var lessonIds = await GetMentorLessonIdsAsync(mentorUserId);

            if (!lessonIds.Contains(dto.LessonId.Value))
            {
                return null;
            }
        }

        var sourceRole = await GetPrimaryRoleNameAsync(mentorUserId);

        var assignment = new Assignment
        {
            BatchId = dto.BatchId,
            LessonId = dto.LessonId,
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            DueAt = DateTime.SpecifyKind(dto.DueAt, DateTimeKind.Utc),
            IsPublished = dto.IsPublished,
            CreatedByUserId = mentorUserId,
            AssignedMentorUserId = mentorUserId,
            SourceRole = sourceRole
        };

        _context.Assignments.Add(assignment);

        await _context.SaveChangesAsync();

        return (await GetAssignmentsAsync(mentorUserId))
            .FirstOrDefault(x => x.AssignmentId == assignment.Id);
    }

    /// <summary>
    /// Deletes assignment for MentorPortalService.
    /// </summary>
    public async Task<bool> DeleteAssignmentAsync(
        Guid mentorUserId,
        Guid assignmentId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var assignment = await _context.Assignments
            .FirstOrDefaultAsync(x =>
                x.Id == assignmentId &&
                batchIds.Contains(x.BatchId));

        if (assignment == null)
        {
            return false;
        }

        _context.Assignments.Remove(assignment);

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Retrieves submissions for MentorPortalService.
    /// </summary>
    public async Task<List<MentorSubmissionDto>> GetSubmissionsAsync(
        Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        return await _context.AssignmentSubmissions
            .Include(x => x.Assignment)
            .Include(x => x.Student)
            .Where(x => batchIds.Contains(x.Assignment.BatchId))
            .OrderByDescending(x => x.SubmittedAt)
            .Select(x => new MentorSubmissionDto
            {
                SubmissionId = x.Id,
                AssignmentId = x.AssignmentId,
                BatchId = x.Assignment.BatchId,
                AssignmentTitle = x.Assignment.Title,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                SubmissionLink = x.SubmissionLink,
                Notes = x.Notes,
                Status = x.Status,
                SubmittedAt = x.SubmittedAt,
                Feedback = x.Feedback
            })
            .ToListAsync();
    }

    /// <summary>
    /// Reviews submission for MentorPortalService.
    /// </summary>
    public async Task<MentorSubmissionDto?> ReviewSubmissionAsync(
        Guid mentorUserId,
        Guid submissionId,
        ReviewAssignmentSubmissionDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var submission = await _context.AssignmentSubmissions
            .Include(x => x.Assignment)
            .FirstOrDefaultAsync(x =>
                x.Id == submissionId &&
                batchIds.Contains(x.Assignment.BatchId));

        if (submission == null)
        {
            return null;
        }

        submission.Status = dto.Status;
        submission.Feedback = dto.Feedback.Trim();
        submission.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return (await GetSubmissionsAsync(mentorUserId))
            .FirstOrDefault(x => x.SubmissionId == submission.Id);
    }

    /// <summary>
    /// Retrieves sessions for MentorPortalService.
    /// </summary>
    public async Task<List<MentorSessionDto>> GetSessionsAsync(Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var sessions = await _context.Sessions
            .Where(x => batchIds.Contains(x.BatchId))
            .OrderByDescending(x => x.StartTime)
            .ToListAsync();

        var result = new List<MentorSessionDto>();

        foreach (var session in sessions)
        {
            result.Add(await MapSessionAsync(session));
        }

        return result;
    }

    /// <summary>
    /// Creates session for MentorPortalService.
    /// </summary>
    public async Task<MentorSessionDto?> CreateSessionAsync(
        Guid mentorUserId,
        CreateMentorSessionDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        if (!batchIds.Contains(dto.BatchId))
        {
            return null;
        }

        var session = new Session
        {
            BatchId = dto.BatchId,
            Title = dto.Title.Trim(),
            MeetLink = dto.MeetLink.Trim(),
            StartTime = DateTime.SpecifyKind(dto.StartTime, DateTimeKind.Utc),
            EndTime = DateTime.SpecifyKind(dto.EndTime, DateTimeKind.Utc)
        };

        _context.Sessions.Add(session);

        await _context.SaveChangesAsync();

        return await MapSessionAsync(session);
    }

    /// <summary>
    /// Creates weekly sessions for MentorPortalService.
    /// </summary>
    public async Task<List<MentorSessionDto>> CreateWeeklySessionsAsync(
        Guid mentorUserId,
        CreateMentorWeeklySessionsDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        if (!batchIds.Contains(dto.BatchId) ||
            string.IsNullOrWhiteSpace(dto.MeetLink) ||
            dto.Days.Count == 0 ||
            dto.EndTime <= dto.StartTime)
        {
            return new List<MentorSessionDto>();
        }

        var weekStart = dto.WeekStartDate.Date;
        var created = new List<Session>();

        foreach (var day in dto.Days.Distinct().OrderBy(x => x))
        {
            var offset = ((int)day - (int)weekStart.DayOfWeek + 7) % 7;
            var date = weekStart.AddDays(offset);
            var startTime = DateTime.SpecifyKind(
                date.Add(dto.StartTime),
                DateTimeKind.Utc);
            var endTime = DateTime.SpecifyKind(
                date.Add(dto.EndTime),
                DateTimeKind.Utc);

            var session = new Session
            {
                BatchId = dto.BatchId,
                Title = $"{dto.TitlePrefix.Trim()} -{day}",
                MeetLink = dto.MeetLink.Trim(),
                StartTime = startTime,
                EndTime = endTime
            };

            _context.Sessions.Add(session);
            created.Add(session);
        }

        await _context.SaveChangesAsync();

        var result = new List<MentorSessionDto>();

        foreach (var session in created)
        {
            result.Add(await MapSessionAsync(session));
        }

        return result;
    }

    /// <summary>
    /// Deletes session for MentorPortalService.
    /// </summary>
    public async Task<bool> DeleteSessionAsync(
        Guid mentorUserId,
        Guid sessionId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var session = await _context.Sessions
            .FirstOrDefaultAsync(x =>
                x.Id == sessionId &&
                batchIds.Contains(x.BatchId));

        if (session == null)
        {
            return false;
        }

        var attendances = await _context.Attendances
            .Where(x => x.SessionId == sessionId)
            .ToListAsync();

        _context.Attendances.RemoveRange(attendances);
        _context.Sessions.Remove(session);

        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// Retrieves attendance roster for MentorPortalService.
    /// </summary>
    public async Task<MentorAttendanceRosterDto?> GetAttendanceRosterAsync(
        Guid mentorUserId,
        Guid sessionId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var session = await _context.Sessions
            .FirstOrDefaultAsync(x =>
                x.Id == sessionId &&
                batchIds.Contains(x.BatchId));

        if (session == null)
        {
            return null;
        }

        var students = await _context.Students
            .Where(x => x.BatchId == session.BatchId)
            .OrderBy(x => x.FullName)
            .ToListAsync();

        var attendance = await _context.Attendances
            .Where(x => x.SessionId == sessionId)
            .ToDictionaryAsync(x => x.StudentId, x => x.Status);

        return new MentorAttendanceRosterDto
        {
            SessionId = session.Id,
            SessionTitle = session.Title,
            Students = students.Select(x => new MentorAttendanceEntryDto
            {
                StudentId = x.Id,
                StudentName = x.FullName,
                Email = x.Email,
                Status = attendance.TryGetValue(x.Id, out var status)
                    ? status
                    : null
            }).ToList()
        };
    }

    /// <summary>
    /// Marks attendance for MentorPortalService.
    /// </summary>
    public async Task<MentorAttendanceRosterDto?> MarkAttendanceAsync(
        Guid mentorUserId,
        Guid sessionId,
        MarkMentorAttendanceDto dto)
    {
        var roster = await GetAttendanceRosterAsync(mentorUserId, sessionId);

        if (roster == null)
        {
            return null;
        }

        var allowedStudentIds = roster.Students
            .Select(x => x.StudentId)
            .ToHashSet();

        foreach (var record in dto.Records)
        {
            if (!allowedStudentIds.Contains(record.StudentId))
            {
                continue;
            }

            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(x =>
                    x.SessionId == sessionId &&
                    x.StudentId == record.StudentId);

            if (attendance == null)
            {
                attendance = new Attendance
                {
                    SessionId = sessionId,
                    StudentId = record.StudentId
                };

                _context.Attendances.Add(attendance);
            }

            attendance.Status = record.Status;
            attendance.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return await GetAttendanceRosterAsync(mentorUserId, sessionId);
    }

    /// <summary>
    /// Retrieves student reports for MentorPortalService.
    /// </summary>
    public async Task<List<MentorStudentReportDto>> GetStudentReportsAsync(
        Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var students = await _context.Students
            .Include(x => x.Batch)
            .Include(x => x.Track)
            .Where(x =>
                x.BatchId.HasValue &&
                batchIds.Contains(x.BatchId.Value))
            .OrderBy(x => x.Batch!.Name)
            .ThenBy(x => x.FullName)
            .ToListAsync();

        var result = new List<MentorStudentReportDto>();

        foreach (var student in students)
        {
            var attendanceRecords = await _context.Attendances
                .Where(x => x.StudentId == student.Id)
                .ToListAsync();

            var assignments = await _context.Assignments
                .Where(x =>
                    x.BatchId == student.BatchId &&
                    x.IsPublished)
                .ToListAsync();

            var assignmentIds = assignments.Select(x => x.Id).ToList();
            var submissions = await _context.AssignmentSubmissions
                .Where(x =>
                    x.StudentId == student.Id &&
                    assignmentIds.Contains(x.AssignmentId))
                .ToListAsync();

            var projectAssignments = assignments
                .Where(x =>
                    x.Title.Contains("project", StringComparison.OrdinalIgnoreCase) ||
                    x.Description.Contains("project", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var projectIds = projectAssignments.Select(x => x.Id).ToList();
            var projectSubmissions = submissions
                .Where(x => projectIds.Contains(x.AssignmentId))
                .ToList();

            var studentModules = await _context.StudentModules
                .Where(x => x.StudentId == student.Id)
                .ToListAsync();

            var progress = studentModules.Count == 0
                ? 0
                : studentModules.Average(x => x.ProgressPercentage);

            result.Add(new MentorStudentReportDto
            {
                StudentId = student.Id,
                BatchId = student.BatchId.GetValueOrDefault(),
                StudentName = student.FullName,
                Email = student.Email,
                BatchName = student.Batch?.Name ?? "Pending",
                TrackName = student.Track.Name,
                AttendancePercentage = await GetAttendancePercentageAsync(
                    new List<Guid> { student.Id }),
                AttendanceMarkedCount = attendanceRecords.Count,
                PresentCount = attendanceRecords.Count(x =>
                    x.Status == AttendanceStatus.Present),
                LateCount = attendanceRecords.Count(x =>
                    x.Status == AttendanceStatus.Late),
                AbsentCount = attendanceRecords.Count(x =>
                    x.Status == AttendanceStatus.Absent),
                AssignmentCount = assignments.Count,
                SubmittedAssignmentCount = submissions.Count,
                ReviewedAssignmentCount = submissions.Count(x =>
                    x.Status == AssignmentSubmissionStatus.Reviewed),
                PendingAssignmentCount = assignments.Count - submissions.Count(x =>
                    x.Status == AssignmentSubmissionStatus.Reviewed),
                ProjectCount = projectAssignments.Count,
                SubmittedProjectCount = projectSubmissions.Count,
                ReviewedProjectCount = projectSubmissions.Count(x =>
                    x.Status == AssignmentSubmissionStatus.Reviewed),
                ExamPassedCount = studentModules.Count(x => x.ExamPassed),
                ExamPendingCount = studentModules.Count(x => !x.ExamPassed),
                ExamAttempts = studentModules.Sum(x => x.ExamAttempts),
                ProgressPercentage = Math.Round(progress, 2)
            });
        }

        return result;
    }

    /// <summary>
    /// Retrieves support tickets for MentorPortalService.
    /// </summary>
    public async Task<List<MentorSupportTicketDto>> GetSupportTicketsAsync(
        Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        return await _context.SupportTickets
            .Include(x => x.Student)
                .ThenInclude(x => x.Batch)
            .Where(x =>
                x.Student.BatchId.HasValue &&
                batchIds.Contains(x.Student.BatchId.Value))
            .OrderBy(x => x.Status == SupportTicketStatus.Resolved)
            .ThenByDescending(x => x.CreatedAt)
            .Select(x => new MentorSupportTicketDto
            {
                Id = x.Id,
                StudentName = x.Student.FullName,
                StudentEmail = x.Student.Email,
                StudentPhoneNumber = x.Student.PhoneNumber,
                BatchId = x.Student.BatchId.GetValueOrDefault(),
                BatchName = x.Student.Batch == null
                    ? "Pending"
                    : x.Student.Batch.Name,
                Subject = x.Subject,
                Message = x.Message,
                Status = x.Status,
                MentorResponse = x.MentorResponse,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync();
    }

    /// <summary>
    /// Performs the respond to support ticket operation for MentorPortalService.
    /// </summary>
    public async Task<MentorSupportTicketDto?> RespondToSupportTicketAsync(
        Guid mentorUserId,
        Guid ticketId,
        RespondSupportTicketDto dto)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var ticket = await _context.SupportTickets
            .Include(x => x.Student)
            .FirstOrDefaultAsync(x =>
                x.Id == ticketId &&
                x.Student.BatchId.HasValue &&
                batchIds.Contains(x.Student.BatchId.Value));

        if (ticket == null)
        {
            return null;
        }

        ticket.Status = dto.Status;
        ticket.MentorResponse = dto.MentorResponse.Trim();
        ticket.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return (await GetSupportTicketsAsync(mentorUserId))
            .FirstOrDefault(x => x.Id == ticket.Id);
    }

    /// <summary>
    /// Determines whether can author curriculum for MentorPortalService.
    /// </summary>
    private async Task<bool> CanAuthorCurriculumAsync(Guid mentorUserId)
    {
        return await UserHasAnyRoleAsync(
            mentorUserId,
            "MainMentor",
            "AssistantMentor",
            "Admin",
            "SuperAdmin");
    }

    /// <summary>
    /// Retrieves primary role name for MentorPortalService.
    /// </summary>
    private async Task<string> GetPrimaryRoleNameAsync(Guid userId)
    {
        var roles = await _axiCoreContext.UserRoles
            .Include(x => x.Role)
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.Name)
            .ToListAsync();

        return AxiPlusRolePriority.FirstOrDefault(roles.Contains) ??
            roles.FirstOrDefault() ??
            string.Empty;
    }

    /// <summary>
    /// Performs the user has any role operation for MentorPortalService.
    /// </summary>
    private async Task<bool> UserHasAnyRoleAsync(
        Guid userId,
        params string[] roleNames)
    {
        return await _axiCoreContext.Users
            .Where(x => x.Id == userId && x.IsActive)
            .Join(
                _axiCoreContext.UserRoles,
                user => user.Id,
                userRole => userRole.UserId,
                (user, userRole) => userRole)
            .Join(
                _axiCoreContext.Roles,
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.Name)
            .AnyAsync(roleName => roleNames.Contains(roleName));
    }

    /// <summary>
    /// Retrieves user names for MentorPortalService.
    /// </summary>
    private async Task<Dictionary<Guid, string>> GetUserNamesAsync(
        IEnumerable<Guid> userIds)
    {
        var idSet = userIds.ToHashSet();

        if (idSet.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await _axiCoreContext.Users
            .Where(x => idSet.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FullName);
    }

    private static readonly string[] AxiPlusRolePriority =
    {
        "SuperAdmin",
        "Admin",
        "MainMentor",
        "AssistantMentor",
        "Student",
        "CollegeCoordinator"
    };

    /// <summary>
    /// Retrieves next module order for MentorPortalService.
    /// </summary>
    private async Task<int> GetNextModuleOrderAsync()
    {
        return (await _context.Modules
            .MaxAsync(x => (int?)x.Order) ?? 0) + 1;
    }

    /// <summary>
    /// Retrieves next track module order for MentorPortalService.
    /// </summary>
    private async Task<int> GetNextTrackModuleOrderAsync(int trackId)
    {
        return (await _context.TrackModules
            .Where(x => x.TrackId == trackId)
            .MaxAsync(x => (int?)x.Order) ?? 0) + 1;
    }

    /// <summary>
    /// Retrieves next lesson order for MentorPortalService.
    /// </summary>
    private async Task<int> GetNextLessonOrderAsync(int moduleId)
    {
        return (await _context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .MaxAsync(x => (int?)x.Order) ?? 0) + 1;
    }

    /// <summary>
    /// Ensures module track link for MentorPortalService.
    /// </summary>
    private async Task EnsureModuleTrackLinkAsync(
        int trackId,
        int moduleId,
        int order)
    {
        var link = await _context.TrackModules
            .FirstOrDefaultAsync(x =>
                x.TrackId == trackId &&
                x.ModuleId == moduleId);

        if (link == null)
        {
            _context.TrackModules.Add(new TrackModule
            {
                TrackId = trackId,
                ModuleId = moduleId,
                Order = order
            });
            return;
        }

        link.Order = order;
    }

    /// <summary>
    /// Ensures student modules for track module for MentorPortalService.
    /// </summary>
    private async Task EnsureStudentModulesForTrackModuleAsync(
        int trackId,
        int moduleId,
        int order)
    {
        var studentIds = await _context.Students
            .Where(x => x.TrackId == trackId)
            .Select(x => x.Id)
            .ToListAsync();

        if (studentIds.Count == 0)
        {
            return;
        }

        var trackModuleIds = await _context.TrackModules
            .Where(x => x.TrackId == trackId)
            .Select(x => x.ModuleId)
            .ToListAsync();

        foreach (var studentId in studentIds)
        {
            var existing = await _context.StudentModules
                .FirstOrDefaultAsync(x =>
                    x.StudentId == studentId &&
                    x.ModuleId == moduleId);

            var hasActiveTrackModule = await _context.StudentModules
                .AnyAsync(x =>
                    x.StudentId == studentId &&
                    trackModuleIds.Contains(x.ModuleId) &&
                    x.Status == ModuleStatus.Active);

            var isFirstOrOnlyModule = order <= 1 || !hasActiveTrackModule;

            if (existing == null)
            {
                _context.StudentModules.Add(new StudentModule
                {
                    Id = Guid.NewGuid(),
                    StudentId = studentId,
                    ModuleId = moduleId,
                    IsUnlocked = isFirstOrOnlyModule,
                    IsCompleted = false,
                    ExamPassed = false,
                    ExamAttempts = 0,
                    ProgressPercentage = 0,
                    Status = isFirstOrOnlyModule
                        ? ModuleStatus.Active
                        : ModuleStatus.Locked,
                    AssignedAt = DateTime.UtcNow
                });
            }
            else if (isFirstOrOnlyModule && !existing.IsCompleted)
            {
                existing.IsUnlocked = true;
                existing.Status = ModuleStatus.Active;
            }

            await EnsureLessonProgressForStudentModuleAsync(studentId, moduleId);
        }
    }

    /// <summary>
    /// Ensures lesson progress for student module for MentorPortalService.
    /// </summary>
    private async Task EnsureLessonProgressForStudentModuleAsync(
        Guid studentId,
        int moduleId)
    {
        var lessonIds = await _context.Lessons
            .Where(x => x.ModuleId == moduleId)
            .Select(x => x.Id)
            .ToListAsync();

        if (lessonIds.Count == 0)
        {
            return;
        }

        var existingLessonIds = await _context.StudentLessonProgresses
            .Where(x =>
                x.StudentId == studentId &&
                lessonIds.Contains(x.LessonId))
            .Select(x => x.LessonId)
            .ToListAsync();

        foreach (var lessonId in lessonIds.Except(existingLessonIds))
        {
            _context.StudentLessonProgresses.Add(new StudentLessonProgress
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                LessonId = lessonId,
                Status = LessonStatus.Pending,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Ensures lesson progress for assigned students for MentorPortalService.
    /// </summary>
    private async Task EnsureLessonProgressForAssignedStudentsAsync(
        int moduleId,
        Guid lessonId)
    {
        var studentIds = await _context.StudentModules
            .Where(x => x.ModuleId == moduleId)
            .Select(x => x.StudentId)
            .Distinct()
            .ToListAsync();

        if (studentIds.Count == 0)
        {
            return;
        }

        var existingStudentIds = await _context.StudentLessonProgresses
            .Where(x =>
                x.LessonId == lessonId &&
                studentIds.Contains(x.StudentId))
            .Select(x => x.StudentId)
            .ToListAsync();

        foreach (var studentId in studentIds.Except(existingStudentIds))
        {
            _context.StudentLessonProgresses.Add(new StudentLessonProgress
            {
                Id = Guid.NewGuid(),
                StudentId = studentId,
                LessonId = lessonId,
                Status = LessonStatus.Pending,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    /// <summary>
    /// Retrieves curriculum module for MentorPortalService.
    /// </summary>
    private async Task<MentorCurriculumModuleDto?> GetCurriculumModuleAsync(
        int moduleId,
        int order)
    {
        var module = await _context.Modules
            .Include(x => x.Lessons)
            .FirstOrDefaultAsync(x => x.Id == moduleId);

        if (module == null)
        {
            return null;
        }

        var trackNames = await _context.TrackModules
            .Include(x => x.Track)
            .Where(x => x.ModuleId == moduleId)
            .OrderBy(x => x.Track.Name)
            .Select(x => x.Track.Name)
            .ToListAsync();

        return MapCurriculumModule(module, order, trackNames);
    }

    /// <summary>
    /// Maps curriculum module for MentorPortalService.
    /// </summary>
    private static MentorCurriculumModuleDto MapCurriculumModule(
        Module module,
        int order,
        List<string> trackNames)
    {
        var lessons = module.Lessons
            .OrderBy(x => x.Order)
            .Select(MapCurriculumLesson)
            .ToList();

        return new MentorCurriculumModuleDto
        {
            ModuleId = module.Id,
            Title = module.Title,
            Description = module.Description,
            Order = order,
            IsPublished = module.IsPublished,
            IsActive = module.IsActive,
            LessonCount = lessons.Count,
            TrackNames = trackNames,
            Lessons = lessons
        };
    }

    /// <summary>
    /// Maps curriculum lesson for MentorPortalService.
    /// </summary>
    private static MentorCurriculumLessonDto MapCurriculumLesson(Lesson lesson)
    {
        return new MentorCurriculumLessonDto
        {
            LessonId = lesson.Id,
            ModuleId = lesson.ModuleId,
            Title = lesson.Title,
            Description = lesson.Description,
            Content = lesson.Content,
            Order = lesson.Order,
            IsPublished = lesson.IsPublished,
            PracticeLink = lesson.PracticeLink
        };
    }

    /// <summary>
    /// Retrieves mentor batch ids for MentorPortalService.
    /// </summary>
    private async Task<List<Guid>> GetMentorBatchIdsAsync(Guid mentorUserId)
    {
        return await _context.Batches
            .Where(x =>
                x.IsActive &&
                (x.MentorId == mentorUserId ||
                 x.AssistantMentorId == mentorUserId))
            .Select(x => x.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves mentor lesson ids for MentorPortalService.
    /// </summary>
    private async Task<List<Guid>> GetMentorLessonIdsAsync(Guid mentorUserId)
    {
        var batchIds = await GetMentorBatchIdsAsync(mentorUserId);

        var trackIds = await _context.Batches
            .Where(x => batchIds.Contains(x.Id))
            .Select(x => x.TrackId)
            .Distinct()
            .ToListAsync();

        var moduleIds = await _context.TrackModules
            .Where(x => trackIds.Contains(x.TrackId))
            .Select(x => x.ModuleId)
            .Distinct()
            .ToListAsync();

        return await _context.Lessons
            .Where(x => moduleIds.Contains(x.ModuleId))
            .Select(x => x.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves attendance percentage for MentorPortalService.
    /// </summary>
    private async Task<decimal> GetAttendancePercentageAsync(
        List<Guid> studentIds)
    {
        if (studentIds.Count == 0)
        {
            return 0;
        }

        var records = await _context.Attendances
            .Where(x => studentIds.Contains(x.StudentId))
            .ToListAsync();

        if (records.Count == 0)
        {
            return 0;
        }

        var attended = records.Count(x =>
            x.Status == AttendanceStatus.Present ||
            x.Status == AttendanceStatus.Late);

        return Math.Round((attended * 100m) / records.Count, 2);
    }

    /// <summary>
    /// Maps session for MentorPortalService.
    /// </summary>
    private async Task<MentorSessionDto> MapSessionAsync(Session session)
    {
        var batch = await _context.Batches
            .FirstAsync(x => x.Id == session.BatchId);

        var studentCount = await _context.Students
            .CountAsync(x => x.BatchId == session.BatchId);

        var attendance = await _context.Attendances
            .Where(x => x.SessionId == session.Id)
            .ToListAsync();

        return new MentorSessionDto
        {
            SessionId = session.Id,
            BatchId = session.BatchId,
            BatchName = batch.Name,
            Title = session.Title,
            MeetLink = session.MeetLink,
            StartTime = session.StartTime,
            EndTime = session.EndTime,
            StudentCount = studentCount,
            MarkedCount = attendance.Count,
            PresentCount = attendance.Count(x =>
                x.Status == AttendanceStatus.Present),
            LateCount = attendance.Count(x =>
                x.Status == AttendanceStatus.Late),
            AbsentCount = attendance.Count(x =>
                x.Status == AttendanceStatus.Absent)
        };
    }
}
