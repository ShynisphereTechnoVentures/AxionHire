using AxiPlus.Application.DTOs.Operations;

namespace AxiPlus.Application.Interfaces;

public interface IOperationsService
{
    /// <summary>
    /// Retrieves mentor profile for IOperationsService.
    /// </summary>
    Task<MentorProfileDto?> GetMentorProfileAsync(Guid userId);

    /// <summary>
    /// Retrieves salary slips for IOperationsService.
    /// </summary>
    Task<List<SalarySlipDto>> GetSalarySlipsAsync(Guid userId);

    /// <summary>
    /// Creates salary slip for IOperationsService.
    /// </summary>
    Task<SalarySlipDto?> CreateSalarySlipAsync(
        Guid adminUserId,
        CreateSalarySlipDto dto);

    /// <summary>
    /// Retrieves mentor meeting requests for IOperationsService.
    /// </summary>
    Task<List<MeetingRequestDto>> GetMentorMeetingRequestsAsync(
        Guid mentorUserId);

    /// <summary>
    /// Retrieves student meeting requests for IOperationsService.
    /// </summary>
    Task<List<MeetingRequestDto>> GetStudentMeetingRequestsAsync(
        Guid studentUserId);

    /// <summary>
    /// Creates meeting request for IOperationsService.
    /// </summary>
    Task<MeetingRequestDto?> CreateMeetingRequestAsync(
        Guid mentorUserId,
        CreateMeetingRequestDto dto);

    /// <summary>
    /// Performs the respond to meeting request operation for IOperationsService.
    /// </summary>
    Task<MeetingRequestDto?> RespondToMeetingRequestAsync(
        Guid studentUserId,
        Guid meetingRequestId,
        RespondMeetingRequestDto dto);

    /// <summary>
    /// Updates meeting follow up for IOperationsService.
    /// </summary>
    Task<MeetingRequestDto?> UpdateMeetingFollowUpAsync(
        Guid mentorUserId,
        Guid meetingRequestId,
        UpdateMeetingFollowUpDto dto);

    /// <summary>
    /// Retrieves student attendance discrepancies for IOperationsService.
    /// </summary>
    Task<List<AttendanceDiscrepancyDto>> GetStudentAttendanceDiscrepanciesAsync(
        Guid studentUserId);

    /// <summary>
    /// Retrieves mentor attendance discrepancies for IOperationsService.
    /// </summary>
    Task<List<AttendanceDiscrepancyDto>> GetMentorAttendanceDiscrepanciesAsync(
        Guid mentorUserId);

    /// <summary>
    /// Creates attendance discrepancy for IOperationsService.
    /// </summary>
    Task<AttendanceDiscrepancyDto?> CreateAttendanceDiscrepancyAsync(
        Guid studentUserId,
        CreateAttendanceDiscrepancyDto dto);

    /// <summary>
    /// Reviews attendance discrepancy for IOperationsService.
    /// </summary>
    Task<AttendanceDiscrepancyDto?> ReviewAttendanceDiscrepancyAsync(
        Guid mentorUserId,
        Guid discrepancyId,
        ReviewAttendanceDiscrepancyDto dto);
}
