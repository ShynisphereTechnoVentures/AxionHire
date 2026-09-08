using System.Net.Http.Headers;
using AxiPlus.Web.Models.StudentPortal;

namespace AxiPlus.Web.Services;

public class StudentPortalApiService
{
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of StudentPortalApiService.
    /// </summary>
    public StudentPortalApiService(AuthorizedApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves live classes for StudentPortalApiService.
    /// </summary>
    public Task<List<StudentLiveClassModel>> GetLiveClassesAsync()
    {
        return GetListAsync<StudentLiveClassModel>(
            "api/student-portal/live-classes");
    }

    /// <summary>
    /// Retrieves recordings for StudentPortalApiService.
    /// </summary>
    public Task<List<StudentRecordingModel>> GetRecordingsAsync()
    {
        return GetListAsync<StudentRecordingModel>(
            "api/student-portal/recordings");
    }

    /// <summary>
    /// Retrieves practice for StudentPortalApiService.
    /// </summary>
    public Task<List<StudentPracticeItemModel>> GetPracticeAsync()
    {
        return GetListAsync<StudentPracticeItemModel>(
            "api/student-portal/practice");
    }

    /// <summary>
    /// Creates practice launch url for StudentPortalApiService.
    /// </summary>
    public async Task<string?> CreatePracticeLaunchUrlAsync(Guid lessonId)
    {
        var launch = await _apiClient.PostAsync<PracticeLaunchResponseModel>(
            $"api/practice-launch/lessons/{lessonId}",
            new { });
        return launch?.RedirectUrl;
    }

    /// <summary>
    /// Retrieves the weekly timetable for the student's assigned batch.
    /// </summary>
    public Task<List<StudentTimetableEntryModel>> GetTimetableAsync()
    {
        return GetListAsync<StudentTimetableEntryModel>(
            "api/student-portal/timetable");
    }

    /// <summary>
    /// Retrieves notifications for StudentPortalApiService.
    /// </summary>
    public Task<List<StudentNotificationModel>> GetNotificationsAsync()
    {
        return GetListAsync<StudentNotificationModel>(
            "api/student-portal/notifications");
    }

    /// <summary>
    /// Marks notification read for StudentPortalApiService.
    /// </summary>
    public async Task<bool> MarkNotificationReadAsync(Guid id)
    {
        return await _apiClient.SendAsync(
            HttpMethod.Post,
            $"api/student-portal/notifications/{id}/read");
    }

    /// <summary>
    /// Retrieves support tickets for StudentPortalApiService.
    /// </summary>
    public Task<List<SupportTicketModel>> GetSupportTicketsAsync()
    {
        return GetListAsync<SupportTicketModel>(
            "api/student-portal/support-tickets");
    }

    /// <summary>
    /// Creates support ticket for StudentPortalApiService.
    /// </summary>
    public async Task<SupportTicketModel?> CreateSupportTicketAsync(
        CreateSupportTicketModel model)
    {
        return await _apiClient.PostAsync<SupportTicketModel>(
            "api/student-portal/support-tickets",
            model);
    }

    /// <summary>
    /// Retrieves list for StudentPortalApiService.
    /// </summary>
    private async Task<List<T>> GetListAsync<T>(string url)
    {
        return await _apiClient.GetListAsync<T>(url);
    }

    private sealed class PracticeLaunchResponseModel
    {
        public string RedirectUrl { get; set; } = string.Empty;
    }
}
