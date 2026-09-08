using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AxiPlus.Web.Models.MentorPortal;

namespace AxiPlus.Web.Services;

public class MentorPortalApiService
{
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of MentorPortalApiService.
    /// </summary>
    public MentorPortalApiService(AuthorizedApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves dashboard for MentorPortalApiService.
    /// </summary>
    public Task<MentorDashboardModel?> GetDashboardAsync()
    {
        return GetAsync<MentorDashboardModel>("api/mentor-portal/dashboard");
    }

    /// <summary>
    /// Retrieves batches for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorBatchModel>> GetBatchesAsync()
    {
        return GetListAsync<MentorBatchModel>("api/mentor-portal/batches");
    }

    /// <summary>
    /// Retrieves students for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorStudentModel>> GetStudentsAsync()
    {
        return GetListAsync<MentorStudentModel>("api/mentor-portal/students");
    }

    /// <summary>
    /// Retrieves lessons for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorLessonOptionModel>> GetLessonsAsync()
    {
        return GetListAsync<MentorLessonOptionModel>("api/mentor-portal/lessons");
    }

    /// <summary>
    /// Retrieves curriculum tracks for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorTrackOptionModel>> GetCurriculumTracksAsync()
    {
        return GetListAsync<MentorTrackOptionModel>(
            "api/mentor-portal/curriculum/tracks");
    }

    /// <summary>
    /// Retrieves curriculum modules for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorModuleOptionModel>> GetCurriculumModulesAsync()
    {
        return GetListAsync<MentorModuleOptionModel>(
            "api/mentor-portal/curriculum/modules");
    }

    /// <summary>
    /// Retrieves curriculum for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorCurriculumTrackModel>> GetCurriculumAsync()
    {
        return GetListAsync<MentorCurriculumTrackModel>(
            "api/mentor-portal/curriculum");
    }

    /// <summary>
    /// Creates curriculum track for MentorPortalApiService.
    /// </summary>
    public Task<MentorTrackOptionModel?> CreateCurriculumTrackAsync(
        CreateMentorCurriculumTrackModel model)
    {
        return PostAsync<MentorTrackOptionModel>(
            "api/mentor-portal/curriculum/tracks",
            model);
    }

    /// <summary>
    /// Creates curriculum module for MentorPortalApiService.
    /// </summary>
    public Task<MentorCurriculumModuleModel?> CreateCurriculumModuleAsync(
        CreateMentorCurriculumModuleModel model)
    {
        return PostAsync<MentorCurriculumModuleModel>(
            "api/mentor-portal/curriculum/modules",
            model);
    }

    /// <summary>
    /// Creates curriculum lesson for MentorPortalApiService.
    /// </summary>
    public Task<MentorCurriculumLessonModel?> CreateCurriculumLessonAsync(
        CreateMentorCurriculumLessonModel model)
    {
        return PostAsync<MentorCurriculumLessonModel>(
            "api/mentor-portal/curriculum/lessons",
            model);
    }

    /// <summary>
    /// Retrieves live classes for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorLiveClassModel>> GetLiveClassesAsync()
    {
        return GetListAsync<MentorLiveClassModel>(
            "api/mentor-portal/live-classes");
    }

    /// <summary>
    /// Creates live class for MentorPortalApiService.
    /// </summary>
    public Task<MentorLiveClassModel?> CreateLiveClassAsync(
        CreateMentorLiveClassModel model)
    {
        return PostAsync<MentorLiveClassModel>(
            "api/mentor-portal/live-classes",
            model);
    }

    /// <summary>
    /// Deletes live class for MentorPortalApiService.
    /// </summary>
    public Task<bool> DeleteLiveClassAsync(Guid liveClassId)
    {
        return DeleteAsync($"api/mentor-portal/live-classes/{liveClassId}");
    }

    /// <summary>
    /// Retrieves assignments for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorAssignmentModel>> GetAssignmentsAsync()
    {
        return GetListAsync<MentorAssignmentModel>(
            "api/mentor-portal/assignments");
    }

    /// <summary>
    /// Creates assignment for MentorPortalApiService.
    /// </summary>
    public Task<MentorAssignmentModel?> CreateAssignmentAsync(
        CreateMentorAssignmentModel model)
    {
        return PostAsync<MentorAssignmentModel>(
            "api/mentor-portal/assignments",
            model);
    }

    /// <summary>
    /// Deletes assignment for MentorPortalApiService.
    /// </summary>
    public Task<bool> DeleteAssignmentAsync(Guid assignmentId)
    {
        return DeleteAsync($"api/mentor-portal/assignments/{assignmentId}");
    }

    /// <summary>
    /// Retrieves submissions for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorSubmissionModel>> GetSubmissionsAsync()
    {
        return GetListAsync<MentorSubmissionModel>(
            "api/mentor-portal/submissions");
    }

    /// <summary>
    /// Reviews submission for MentorPortalApiService.
    /// </summary>
    public Task<MentorSubmissionModel?> ReviewSubmissionAsync(
        Guid submissionId,
        ReviewAssignmentSubmissionModel model)
    {
        return PostAsync<MentorSubmissionModel>(
            $"api/mentor-portal/submissions/{submissionId}/review",
            model);
    }

    /// <summary>
    /// Retrieves sessions for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorSessionModel>> GetSessionsAsync()
    {
        return GetListAsync<MentorSessionModel>("api/mentor-portal/sessions");
    }

    /// <summary>
    /// Creates session for MentorPortalApiService.
    /// </summary>
    public Task<MentorSessionModel?> CreateSessionAsync(
        CreateMentorSessionModel model)
    {
        return PostAsync<MentorSessionModel>(
            "api/mentor-portal/sessions",
            model);
    }

    /// <summary>
    /// Creates weekly sessions for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorSessionModel>> CreateWeeklySessionsAsync(
        CreateMentorWeeklySessionsModel model)
    {
        return PostListAsync<MentorSessionModel>(
            "api/mentor-portal/weekly-sessions",
            model);
    }

    /// <summary>
    /// Deletes session for MentorPortalApiService.
    /// </summary>
    public Task<bool> DeleteSessionAsync(Guid sessionId)
    {
        return DeleteAsync($"api/mentor-portal/sessions/{sessionId}");
    }

    /// <summary>
    /// Retrieves attendance roster for MentorPortalApiService.
    /// </summary>
    public Task<MentorAttendanceRosterModel?> GetAttendanceRosterAsync(
        Guid sessionId)
    {
        return GetAsync<MentorAttendanceRosterModel>(
            $"api/mentor-portal/sessions/{sessionId}/attendance");
    }

    /// <summary>
    /// Marks attendance for MentorPortalApiService.
    /// </summary>
    public Task<MentorAttendanceRosterModel?> MarkAttendanceAsync(
        Guid sessionId,
        MarkMentorAttendanceModel model)
    {
        return PostAsync<MentorAttendanceRosterModel>(
            $"api/mentor-portal/sessions/{sessionId}/attendance",
            model);
    }

    /// <summary>
    /// Retrieves student reports for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorStudentReportModel>> GetStudentReportsAsync()
    {
        return GetListAsync<MentorStudentReportModel>(
            "api/mentor-portal/student-reports");
    }

    /// <summary>
    /// Retrieves support tickets for MentorPortalApiService.
    /// </summary>
    public Task<List<MentorSupportTicketModel>> GetSupportTicketsAsync()
    {
        return GetListAsync<MentorSupportTicketModel>(
            "api/mentor-portal/support-tickets");
    }

    /// <summary>
    /// Performs the respond to support ticket operation for MentorPortalApiService.
    /// </summary>
    public Task<MentorSupportTicketModel?> RespondToSupportTicketAsync(
        Guid ticketId,
        RespondSupportTicketModel model)
    {
        return PostAsync<MentorSupportTicketModel>(
            $"api/mentor-portal/support-tickets/{ticketId}/respond",
            model);
    }

    /// <summary>
    /// Retrieves list for MentorPortalApiService.
    /// </summary>
    private async Task<List<T>> GetListAsync<T>(string url)
    {
        return await _apiClient.GetListAsync<T>(url);
    }

    /// <summary>
    /// Retrieves data for MentorPortalApiService.
    /// </summary>
    private Task<T?> GetAsync<T>(string url)
    {
        return _apiClient.GetAsync<T>(url);
    }

    /// <summary>
    /// Performs the post operation for MentorPortalApiService.
    /// </summary>
    private Task<T?> PostAsync<T>(string url, object body)
    {
        return _apiClient.PostAsync<T>(url, body);
    }

    /// <summary>
    /// Performs the post list operation for MentorPortalApiService.
    /// </summary>
    private async Task<List<T>> PostListAsync<T>(string url, object body)
    {
        return await _apiClient.PostListAsync<T>(url, body);
    }

    /// <summary>
    /// Deletes data for MentorPortalApiService.
    /// </summary>
    private Task<bool> DeleteAsync(string url)
    {
        return _apiClient.SendAsync(HttpMethod.Delete, url);
    }
}
