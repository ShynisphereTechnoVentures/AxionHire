using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AxiPlus.Web.Models.Operations;

namespace AxiPlus.Web.Services;

public class OperationsApiService
{
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of OperationsApiService.
    /// </summary>
    public OperationsApiService(AuthorizedApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves mentor profile for OperationsApiService.
    /// </summary>
    public Task<MentorProfileModel?> GetMentorProfileAsync()
    {
        return GetAsync<MentorProfileModel>("api/operations/mentor/profile");
    }

    /// <summary>
    /// Creates salary slip for OperationsApiService.
    /// </summary>
    public Task<SalarySlipModel?> CreateSalarySlipAsync(
        CreateSalarySlipModel model)
    {
        return PostAsync<SalarySlipModel>(
            "api/operations/admin/salary-slips",
            model);
    }

    /// <summary>
    /// Retrieves mentor meeting requests for OperationsApiService.
    /// </summary>
    public Task<List<MeetingRequestModel>> GetMentorMeetingRequestsAsync()
    {
        return GetListAsync<MeetingRequestModel>(
            "api/operations/mentor/meeting-requests");
    }

    /// <summary>
    /// Creates meeting request for OperationsApiService.
    /// </summary>
    public Task<MeetingRequestModel?> CreateMeetingRequestAsync(
        CreateMeetingRequestModel model)
    {
        return PostAsync<MeetingRequestModel>(
            "api/operations/mentor/meeting-requests",
            model);
    }

    /// <summary>
    /// Updates meeting follow up for OperationsApiService.
    /// </summary>
    public Task<MeetingRequestModel?> UpdateMeetingFollowUpAsync(
        Guid id,
        UpdateMeetingFollowUpModel model)
    {
        return PostAsync<MeetingRequestModel>(
            $"api/operations/mentor/meeting-requests/{id}/follow-up",
            model);
    }

    /// <summary>
    /// Retrieves mentor attendance discrepancies for OperationsApiService.
    /// </summary>
    public Task<List<AttendanceDiscrepancyModel>>
        GetMentorAttendanceDiscrepanciesAsync()
    {
        return GetListAsync<AttendanceDiscrepancyModel>(
            "api/operations/mentor/attendance-discrepancies");
    }

    /// <summary>
    /// Reviews attendance discrepancy for OperationsApiService.
    /// </summary>
    public Task<AttendanceDiscrepancyModel?> ReviewAttendanceDiscrepancyAsync(
        Guid id,
        ReviewAttendanceDiscrepancyModel model)
    {
        return PostAsync<AttendanceDiscrepancyModel>(
            $"api/operations/mentor/attendance-discrepancies/{id}/review",
            model);
    }

    /// <summary>
    /// Retrieves student meeting requests for OperationsApiService.
    /// </summary>
    public Task<List<MeetingRequestModel>> GetStudentMeetingRequestsAsync()
    {
        return GetListAsync<MeetingRequestModel>(
            "api/operations/student/meeting-requests");
    }

    /// <summary>
    /// Performs the respond to meeting request operation for OperationsApiService.
    /// </summary>
    public Task<MeetingRequestModel?> RespondToMeetingRequestAsync(
        Guid id,
        RespondMeetingRequestModel model)
    {
        return PostAsync<MeetingRequestModel>(
            $"api/operations/student/meeting-requests/{id}/respond",
            model);
    }

    /// <summary>
    /// Retrieves student attendance discrepancies for OperationsApiService.
    /// </summary>
    public Task<List<AttendanceDiscrepancyModel>>
        GetStudentAttendanceDiscrepanciesAsync()
    {
        return GetListAsync<AttendanceDiscrepancyModel>(
            "api/operations/student/attendance-discrepancies");
    }

    /// <summary>
    /// Creates attendance discrepancy for OperationsApiService.
    /// </summary>
    public Task<AttendanceDiscrepancyModel?> CreateAttendanceDiscrepancyAsync(
        CreateAttendanceDiscrepancyModel model)
    {
        return PostAsync<AttendanceDiscrepancyModel>(
            "api/operations/student/attendance-discrepancies",
            model);
    }

    /// <summary>
    /// Retrieves list for OperationsApiService.
    /// </summary>
    private async Task<List<T>> GetListAsync<T>(string url)
    {
        return await _apiClient.GetListAsync<T>(url);
    }

    /// <summary>
    /// Retrieves data for OperationsApiService.
    /// </summary>
    private Task<T?> GetAsync<T>(string url)
    {
        return _apiClient.GetAsync<T>(url);
    }

    /// <summary>
    /// Performs the post operation for OperationsApiService.
    /// </summary>
    private Task<T?> PostAsync<T>(string url, object body)
    {
        return _apiClient.PostAsync<T>(url, body);
    }
}
