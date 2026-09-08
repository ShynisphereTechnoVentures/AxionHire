using AxiPlus.Application.DTOs.Dashboard;
using AxiPlus.Application.Interfaces;
using AxiCore.Persistence;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;

    /// <summary>
    /// Initializes a new instance of DashboardService.
    /// </summary>
    public DashboardService(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
    }

    /// <summary>
    /// Retrieves student dashboard for DashboardService.
    /// </summary>
    public async Task<StudentDashboardDto>
        GetStudentDashboardAsync(Guid studentId)
    {
        var student = await _context.Students
           .Include(x => x.Track)
           .Include(x => x.Batch)
           .FirstOrDefaultAsync(x => x.UserId == studentId);

        if (student == null)
        {
            return new StudentDashboardDto();
        }

        var currentTrackModuleIds = await _context.TrackModules
            .Where(x => x.TrackId == student.TrackId)
            .Select(x => x.ModuleId)
            .ToListAsync();

        var studentModule = await _context.StudentModules
    .Include(x => x.Module)
    .Where(x => x.StudentId == student.Id &&
        currentTrackModuleIds.Contains(x.ModuleId) &&
        x.Status == ModuleStatus.Active)
    .OrderByDescending(x => x.AssignedAt)
    .FirstOrDefaultAsync();

        var currentTrackLessonIds = await _context.Lessons
            .Where(x => currentTrackModuleIds.Contains(x.ModuleId))
            .Select(x => x.Id)
            .ToListAsync();

        var lessonProgress = await _context.StudentLessonProgresses
    .Include(x => x.Lesson)
    .Where(x =>
        x.StudentId == student.Id &&
        currentTrackLessonIds.Contains(x.LessonId))
    .OrderBy(x => x.IsCompleted)
    .ThenBy(x => x.Lesson.Order)
    .FirstOrDefaultAsync();

        var totalAttendance = await _context.Attendances
    .CountAsync(x => x.StudentId == student.Id);

        var presentAttendance = await _context.Attendances
            .CountAsync(x =>
                x.StudentId == student.Id &&
                x.Status == AttendanceStatus.Present);

        var attendancePercentage =
            totalAttendance == 0
                ? 0
                : (presentAttendance * 100) / totalAttendance;

        var totalLessons = currentTrackLessonIds.Count;

        var completedLessons =
            await _context.StudentLessonProgresses
                .CountAsync(x =>
                    x.StudentId == student.Id &&
                    currentTrackLessonIds.Contains(x.LessonId) &&
                    x.IsCompleted);

        var progressPercentage =
            totalLessons == 0
                ? 0
                : (completedLessons * 100) / totalLessons;

        var pendingAssignments = await _context.Assignments
            .Where(x =>
                x.BatchId == student.BatchId &&
                x.IsPublished)
            .CountAsync(x =>
                !_context.AssignmentSubmissions.Any(s =>
                    s.AssignmentId == x.Id &&
                    s.StudentId == student.Id));

        var mentorNames = await GetUserNamesAsync(
            new[] { student.Batch?.MentorId, student.Batch?.AssistantMentorId }
                .Where(x => x.HasValue)
                .Select(x => x!.Value));

        return new StudentDashboardDto
        {
            StudentName = student.FullName,

            TrackName = student.Track.Name,

            BatchName = student.Batch?.Name ?? "Pending",

            MainMentor = student.Batch?.MentorId is Guid mentorId &&
                mentorNames.TryGetValue(mentorId, out var mentorName)
                    ? mentorName
                    : "Not Assigned",

            AssistantMentor = student.Batch?.AssistantMentorId is Guid assistantMentorId &&
                mentorNames.TryGetValue(assistantMentorId, out var assistantMentorName)
                    ? assistantMentorName
                    : "Not Assigned",


            CurrentModule =
    studentModule?.Module?.Title
    ?? "No Module Assigned",

            CurrentLesson =
    lessonProgress?.Lesson?.Title
    ?? "No Lesson Assigned",


            AttendancePercentage = attendancePercentage,

            ProgressPercentage = progressPercentage,

            PendingAssignments = pendingAssignments



        };
    }

    /// <summary>
    /// Retrieves user names for DashboardService.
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
}
