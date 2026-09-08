using AxiPlus.Application.DTOs.AdminPortal;

namespace AxiPlus.Application.Interfaces;

public interface IAdminPortalService
{
    /// <summary>
    /// Retrieves dashboard for IAdminPortalService.
    /// </summary>
    Task<AdminDashboardDto> GetDashboardAsync();

    /// <summary>
    /// Retrieves roles for IAdminPortalService.
    /// </summary>
    Task<List<AdminRoleDto>> GetRolesAsync();

    /// <summary>
    /// Retrieves users for IAdminPortalService.
    /// </summary>
    Task<List<AdminUserDto>> GetUsersAsync();

    /// <summary>
    /// Creates user for IAdminPortalService.
    /// </summary>
    Task<AdminUserDto?> CreateUserAsync(CreateAdminUserDto dto);

    /// <summary>
    /// Updates user status for IAdminPortalService.
    /// </summary>
    Task<AdminUserDto?> UpdateUserStatusAsync(
        Guid userId,
        UpdateUserStatusDto dto);

    /// <summary>
    /// Retrieves tracks for IAdminPortalService.
    /// </summary>
    Task<List<AdminTrackDto>> GetTracksAsync();

    /// <summary>
    /// Creates track for IAdminPortalService.
    /// </summary>
    Task<AdminTrackDto?> CreateTrackAsync(CreateAdminTrackDto dto);

    /// <summary>
    /// Retrieves batches for IAdminPortalService.
    /// </summary>
    Task<List<AdminBatchDto>> GetBatchesAsync();

    /// <summary>
    /// Creates batch for IAdminPortalService.
    /// </summary>
    Task<AdminBatchDto?> CreateBatchAsync(CreateAdminBatchDto dto);

    /// <summary>
    /// Updates batch mentors for IAdminPortalService.
    /// </summary>
    Task<AdminBatchDto?> UpdateBatchMentorsAsync(
        Guid batchId,
        UpdateAdminBatchMentorsDto dto);

    /// <summary>
    /// Retrieves the weekly timetable configured for a batch.
    /// </summary>
    Task<List<AdminBatchTimetableEntryDto>> GetBatchTimetableAsync(Guid batchId);

    /// <summary>
    /// Adds a validated, non-overlapping timetable entry to a batch.
    /// </summary>
    Task<BatchTimetableMutationResultDto> CreateBatchTimetableEntryAsync(
        Guid batchId,
        SaveAdminBatchTimetableEntryDto dto);

    /// <summary>
    /// Updates a timetable entry while preserving batch ownership and overlap rules.
    /// </summary>
    Task<BatchTimetableMutationResultDto> UpdateBatchTimetableEntryAsync(
        Guid batchId,
        Guid entryId,
        SaveAdminBatchTimetableEntryDto dto);

    /// <summary>
    /// Deletes a timetable entry owned by the selected batch.
    /// </summary>
    Task<bool> DeleteBatchTimetableEntryAsync(Guid batchId, Guid entryId);

    /// <summary>
    /// Retrieves persistent administrator notifications, optionally unread only.
    /// </summary>
    Task<List<AdminNotificationDto>> GetNotificationsAsync(bool unreadOnly);

    /// <summary>
    /// Marks one administrator notification as read.
    /// </summary>
    Task<bool> MarkNotificationReadAsync(Guid notificationId);

    /// <summary>
    /// Marks every unread administrator notification as read.
    /// </summary>
    Task<int> MarkAllNotificationsReadAsync();


    /// <summary>
    /// Retrieves students for IAdminPortalService.
    /// </summary>
    Task<List<AdminStudentDto>> GetStudentsAsync();

    /// <summary>
    /// Updates student billing status for IAdminPortalService.
    /// </summary>
    Task<AdminStudentDto?> UpdateStudentBillingStatusAsync(
        Guid studentId,
        UpdateAdminStudentBillingStatusDto dto);

    /// <summary>
    /// Updates student product access for IAdminPortalService.
    /// </summary>
    Task<AdminStudentDto?> UpdateStudentProductAccessAsync(
        Guid studentId,
        UpdateAdminStudentProductAccessDto dto);

    /// <summary>
    /// Retrieves modules for IAdminPortalService.
    /// </summary>
    Task<List<AdminModuleDto>> GetModulesAsync();

    /// <summary>
    /// Creates module for IAdminPortalService.
    /// </summary>
    Task<AdminModuleDto?> CreateModuleAsync(CreateAdminModuleDto dto);

    /// <summary>
    /// Retrieves support tickets for IAdminPortalService.
    /// </summary>
    Task<List<AdminSupportTicketDto>> GetSupportTicketsAsync();

    /// <summary>
    /// Retrieves assignment submissions for IAdminPortalService.
    /// </summary>
    Task<List<AdminAssignmentSubmissionDto>> GetAssignmentSubmissionsAsync();

    /// <summary>
    /// Retrieves attendance discrepancies for IAdminPortalService.
    /// </summary>
    Task<List<AdminAttendanceDiscrepancyDto>> GetAttendanceDiscrepanciesAsync();

    /// <summary>
    /// Retrieves payments for IAdminPortalService.
    /// </summary>
    Task<List<AdminPaymentDto>> GetPaymentsAsync();

    /// <summary>
    /// Retrieves batch billing for IAdminPortalService.
    /// </summary>
    Task<List<AdminBatchBillingDto>> GetBatchBillingAsync();
}
