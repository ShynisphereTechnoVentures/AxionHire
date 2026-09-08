using AxiPlus.Application.DTOs.MentorPortal;

namespace AxiPlus.Application.Interfaces;

public interface IMentorPortalService
{
    /// <summary>
    /// Retrieves dashboard for IMentorPortalService.
    /// </summary>
    Task<MentorDashboardDto?> GetDashboardAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves batches for IMentorPortalService.
    /// </summary>
    Task<List<MentorBatchDto>> GetBatchesAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves students for IMentorPortalService.
    /// </summary>
    Task<List<MentorStudentDto>> GetStudentsAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves lesson options for IMentorPortalService.
    /// </summary>
    Task<List<MentorLessonOptionDto>> GetLessonOptionsAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves track options for IMentorPortalService.
    /// </summary>
    Task<List<MentorTrackOptionDto>> GetTrackOptionsAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves module options for IMentorPortalService.
    /// </summary>
    Task<List<MentorModuleOptionDto>> GetModuleOptionsAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves curriculum for IMentorPortalService.
    /// </summary>
    Task<List<MentorCurriculumTrackDto>> GetCurriculumAsync(Guid mentorUserId);

    /// <summary>
    /// Creates curriculum track for IMentorPortalService.
    /// </summary>
    Task<MentorTrackOptionDto?> CreateCurriculumTrackAsync(
        Guid mentorUserId,
        CreateMentorCurriculumTrackDto dto);

    /// <summary>
    /// Creates curriculum module for IMentorPortalService.
    /// </summary>
    Task<MentorCurriculumModuleDto?> CreateCurriculumModuleAsync(
        Guid mentorUserId,
        CreateMentorCurriculumModuleDto dto);

    /// <summary>
    /// Creates curriculum lesson for IMentorPortalService.
    /// </summary>
    Task<MentorCurriculumLessonDto?> CreateCurriculumLessonAsync(
        Guid mentorUserId,
        CreateMentorCurriculumLessonDto dto);

    /// <summary>
    /// Retrieves live classes for IMentorPortalService.
    /// </summary>
    Task<List<MentorLiveClassDto>> GetLiveClassesAsync(Guid mentorUserId);

    /// <summary>
    /// Creates live class for IMentorPortalService.
    /// </summary>
    Task<MentorLiveClassDto?> CreateLiveClassAsync(
        Guid mentorUserId,
        CreateMentorLiveClassDto dto);

    /// <summary>
    /// Deletes live class for IMentorPortalService.
    /// </summary>
    Task<bool> DeleteLiveClassAsync(Guid mentorUserId, Guid liveClassId);

    /// <summary>
    /// Retrieves assignments for IMentorPortalService.
    /// </summary>
    Task<List<MentorAssignmentDto>> GetAssignmentsAsync(Guid mentorUserId);

    /// <summary>
    /// Creates assignment for IMentorPortalService.
    /// </summary>
    Task<MentorAssignmentDto?> CreateAssignmentAsync(
        Guid mentorUserId,
        CreateMentorAssignmentDto dto);

    /// <summary>
    /// Deletes assignment for IMentorPortalService.
    /// </summary>
    Task<bool> DeleteAssignmentAsync(Guid mentorUserId, Guid assignmentId);

    /// <summary>
    /// Retrieves submissions for IMentorPortalService.
    /// </summary>
    Task<List<MentorSubmissionDto>> GetSubmissionsAsync(Guid mentorUserId);

    /// <summary>
    /// Reviews submission for IMentorPortalService.
    /// </summary>
    Task<MentorSubmissionDto?> ReviewSubmissionAsync(
        Guid mentorUserId,
        Guid submissionId,
        ReviewAssignmentSubmissionDto dto);

    /// <summary>
    /// Retrieves sessions for IMentorPortalService.
    /// </summary>
    Task<List<MentorSessionDto>> GetSessionsAsync(Guid mentorUserId);

    /// <summary>
    /// Creates session for IMentorPortalService.
    /// </summary>
    Task<MentorSessionDto?> CreateSessionAsync(
        Guid mentorUserId,
        CreateMentorSessionDto dto);

    /// <summary>
    /// Creates weekly sessions for IMentorPortalService.
    /// </summary>
    Task<List<MentorSessionDto>> CreateWeeklySessionsAsync(
        Guid mentorUserId,
        CreateMentorWeeklySessionsDto dto);

    /// <summary>
    /// Deletes session for IMentorPortalService.
    /// </summary>
    Task<bool> DeleteSessionAsync(Guid mentorUserId, Guid sessionId);

    /// <summary>
    /// Retrieves attendance roster for IMentorPortalService.
    /// </summary>
    Task<MentorAttendanceRosterDto?> GetAttendanceRosterAsync(
        Guid mentorUserId,
        Guid sessionId);

    /// <summary>
    /// Marks attendance for IMentorPortalService.
    /// </summary>
    Task<MentorAttendanceRosterDto?> MarkAttendanceAsync(
        Guid mentorUserId,
        Guid sessionId,
        MarkMentorAttendanceDto dto);

    /// <summary>
    /// Retrieves student reports for IMentorPortalService.
    /// </summary>
    Task<List<MentorStudentReportDto>> GetStudentReportsAsync(Guid mentorUserId);

    /// <summary>
    /// Retrieves support tickets for IMentorPortalService.
    /// </summary>
    Task<List<MentorSupportTicketDto>> GetSupportTicketsAsync(Guid mentorUserId);

    /// <summary>
    /// Performs the respond to support ticket operation for IMentorPortalService.
    /// </summary>
    Task<MentorSupportTicketDto?> RespondToSupportTicketAsync(
        Guid mentorUserId,
        Guid ticketId,
        RespondSupportTicketDto dto);
}
