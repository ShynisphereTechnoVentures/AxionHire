using AxiPlus.Application.DTOs.StudentPortal;

namespace AxiPlus.Application.Interfaces;

public interface IStudentPortalService
{
    /// <summary>
    /// Retrieves live classes for IStudentPortalService.
    /// </summary>
    Task<List<StudentLiveClassDto>> GetLiveClassesAsync(string email);

    /// <summary>
    /// Retrieves recordings for IStudentPortalService.
    /// </summary>
    Task<List<StudentRecordingDto>> GetRecordingsAsync(string email);

    /// <summary>
    /// Retrieves practice for IStudentPortalService.
    /// </summary>
    Task<List<StudentPracticeItemDto>> GetPracticeAsync(string email);

    /// <summary>
    /// Retrieves the weekly timetable for the student's assigned batch.
    /// </summary>
    Task<List<StudentTimetableEntryDto>> GetTimetableAsync(string email);

    /// <summary>
    /// Retrieves notifications for IStudentPortalService.
    /// </summary>
    Task<List<StudentNotificationDto>> GetNotificationsAsync(string email);

    /// <summary>
    /// Marks notification read for IStudentPortalService.
    /// </summary>
    Task<bool> MarkNotificationReadAsync(string email, Guid notificationId);

    /// <summary>
    /// Retrieves support tickets for IStudentPortalService.
    /// </summary>
    Task<List<SupportTicketDto>> GetSupportTicketsAsync(string email);

    /// <summary>
    /// Creates support ticket for IStudentPortalService.
    /// </summary>
    Task<SupportTicketDto?> CreateSupportTicketAsync(
        string email,
        CreateSupportTicketDto dto);
}
