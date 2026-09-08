using System.Reflection;
using System.Security.Claims;
using AxiPlus.Application.DTOs.MentorPortal;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Authorize(Roles = "MainMentor,AssistantMentor")]
[Route("api/mentor-portal")]
public class MentorPortalController : ControllerBase
{
    private readonly IMentorPortalService _mentorPortalService;

    /// <summary>
    /// Initializes a new instance of MentorPortalController.
    /// </summary>
    public MentorPortalController(IMentorPortalService mentorPortalService)
    {
        _mentorPortalService = mentorPortalService;
    }

    /// <summary>
    /// Retrieves dashboard for MentorPortalController.
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetDashboardAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves batches for MentorPortalController.
    /// </summary>
    [HttpGet("batches")]
    public async Task<IActionResult> GetBatches()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetBatchesAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves students for MentorPortalController.
    /// </summary>
    [HttpGet("students")]
    public async Task<IActionResult> GetStudents()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetStudentsAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves lesson options for MentorPortalController.
    /// </summary>
    [HttpGet("lessons")]
    public async Task<IActionResult> GetLessonOptions()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetLessonOptionsAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves curriculum tracks for MentorPortalController.
    /// </summary>
    [HttpGet("curriculum/tracks")]
    public async Task<IActionResult> GetCurriculumTracks()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetTrackOptionsAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves curriculum modules for MentorPortalController.
    /// </summary>
    [HttpGet("curriculum/modules")]
    public async Task<IActionResult> GetCurriculumModules()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetModuleOptionsAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves curriculum for MentorPortalController.
    /// </summary>
    [HttpGet("curriculum")]
    public async Task<IActionResult> GetCurriculum()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetCurriculumAsync(userId.Value));
    }

    /// <summary>
    /// Creates curriculum track for MentorPortalController.
    /// </summary>
    [HttpPost("curriculum/tracks")]
    public async Task<IActionResult> CreateCurriculumTrack(
        CreateMentorCurriculumTrackDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Level) ||
            string.IsNullOrWhiteSpace(dto.BatchPrefix))
        {
            return BadRequest("Track name, level, and batch prefix are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateCurriculumTrackAsync(
            userId.Value,
            dto);

        return result == null ? BadRequest("Track could not be created.") : Ok(result);
    }

    /// <summary>
    /// Creates curriculum module for MentorPortalController.
    /// </summary>
    [HttpPost("curriculum/modules")]
    public async Task<IActionResult> CreateCurriculumModule(
        CreateMentorCurriculumModuleDto dto)
    {
        if (dto.TrackId <= 0 ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return BadRequest("Track and module title are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateCurriculumModuleAsync(
            userId.Value,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Creates curriculum lesson for MentorPortalController.
    /// </summary>
    [HttpPost("curriculum/lessons")]
    public async Task<IActionResult> CreateCurriculumLesson(
        CreateMentorCurriculumLessonDto dto)
    {
        if (dto.ModuleId <= 0 ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return BadRequest("Module and lesson title are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateCurriculumLessonAsync(
            userId.Value,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Retrieves live classes for MentorPortalController.
    /// </summary>
    [HttpGet("live-classes")]
    public async Task<IActionResult> GetLiveClasses()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetLiveClassesAsync(userId.Value));
    }

    /// <summary>
    /// Creates live class for MentorPortalController.
    /// </summary>
    [HttpPost("live-classes")]
    public async Task<IActionResult> CreateLiveClass(
        CreateMentorLiveClassDto dto)
    {
        if (dto.LessonId == Guid.Empty ||
            string.IsNullOrWhiteSpace(dto.MeetingLink))
        {
            return BadRequest("Lesson and meeting link are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateLiveClassAsync(
            userId.Value,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Deletes live class for MentorPortalController.
    /// </summary>
    [HttpDelete("live-classes/{liveClassId:guid}")]
    public async Task<IActionResult> DeleteLiveClass(Guid liveClassId)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var deleted = await _mentorPortalService.DeleteLiveClassAsync(
            userId.Value,
            liveClassId);

        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Retrieves assignments for MentorPortalController.
    /// </summary>
    [HttpGet("assignments")]
    public async Task<IActionResult> GetAssignments()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetAssignmentsAsync(userId.Value));
    }

    /// <summary>
    /// Creates assignment for MentorPortalController.
    /// </summary>
    [HttpPost("assignments")]
    public async Task<IActionResult> CreateAssignment(
        CreateMentorAssignmentDto dto)
    {
        if (dto.BatchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return BadRequest("Batch and title are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateAssignmentAsync(
            userId.Value,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Deletes assignment for MentorPortalController.
    /// </summary>
    [HttpDelete("assignments/{assignmentId:guid}")]
    public async Task<IActionResult> DeleteAssignment(Guid assignmentId)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var deleted = await _mentorPortalService.DeleteAssignmentAsync(
            userId.Value,
            assignmentId);

        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Retrieves submissions for MentorPortalController.
    /// </summary>
    [HttpGet("submissions")]
    public async Task<IActionResult> GetSubmissions()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetSubmissionsAsync(userId.Value));
    }

    /// <summary>
    /// Reviews submission for MentorPortalController.
    /// </summary>
    [HttpPost("submissions/{submissionId:guid}/review")]
    public async Task<IActionResult> ReviewSubmission(
        Guid submissionId,
        ReviewAssignmentSubmissionDto dto)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.ReviewSubmissionAsync(
            userId.Value,
            submissionId,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Retrieves sessions for MentorPortalController.
    /// </summary>
    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetSessionsAsync(userId.Value));
    }

    /// <summary>
    /// Creates session for MentorPortalController.
    /// </summary>
    [HttpPost("sessions")]
    public async Task<IActionResult> CreateSession(
        CreateMentorSessionDto dto)
    {
        if (dto.BatchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(dto.Title))
        {
            return BadRequest("Batch and title are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateSessionAsync(
            userId.Value,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Creates weekly sessions for MentorPortalController.
    /// </summary>
    [HttpPost("weekly-sessions")]
    public async Task<IActionResult> CreateWeeklySessions(
        CreateMentorWeeklySessionsDto dto)
    {
        if (dto.BatchId == Guid.Empty ||
            string.IsNullOrWhiteSpace(dto.MeetLink) ||
            dto.Days.Count == 0)
        {
            return BadRequest("Batch, meeting link, and at least one day are required.");
        }

        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.CreateWeeklySessionsAsync(
            userId.Value,
            dto);

        return result.Count == 0 ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Deletes session for MentorPortalController.
    /// </summary>
    [HttpDelete("sessions/{sessionId:guid}")]
    public async Task<IActionResult> DeleteSession(Guid sessionId)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var deleted = await _mentorPortalService.DeleteSessionAsync(
            userId.Value,
            sessionId);

        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Retrieves attendance roster for MentorPortalController.
    /// </summary>
    [HttpGet("sessions/{sessionId:guid}/attendance")]
    public async Task<IActionResult> GetAttendanceRoster(Guid sessionId)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.GetAttendanceRosterAsync(
            userId.Value,
            sessionId);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Marks attendance for MentorPortalController.
    /// </summary>
    [HttpPost("sessions/{sessionId:guid}/attendance")]
    public async Task<IActionResult> MarkAttendance(
        Guid sessionId,
        MarkMentorAttendanceDto dto)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.MarkAttendanceAsync(
            userId.Value,
            sessionId,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Retrieves student reports for MentorPortalController.
    /// </summary>
    [HttpGet("student-reports")]
    public async Task<IActionResult> GetStudentReports()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetStudentReportsAsync(userId.Value));
    }

    /// <summary>
    /// Retrieves support tickets for MentorPortalController.
    /// </summary>
    [HttpGet("support-tickets")]
    public async Task<IActionResult> GetSupportTickets()
    {
        var userId = GetUserId();

        return userId == null
            ? Unauthorized()
            : Ok(await _mentorPortalService.GetSupportTicketsAsync(userId.Value));
    }

    /// <summary>
    /// Performs the respond to support ticket operation for MentorPortalController.
    /// </summary>
    [HttpPost("support-tickets/{ticketId:guid}/respond")]
    public async Task<IActionResult> RespondToSupportTicket(
        Guid ticketId,
        RespondSupportTicketDto dto)
    {
        var userId = GetUserId();

        if (userId == null)
        {
            return Unauthorized();
        }

        var result = await _mentorPortalService.RespondToSupportTicketAsync(
            userId.Value,
            ticketId,
            dto);

        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// Retrieves user id for MentorPortalController.
    /// </summary>
    private Guid? GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userId, out var id)
            ? id
            : null;
    }
}
