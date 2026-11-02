using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AxiPlus.Domain.Enums;
using AxiPlus.Web.Models.AdminPortal;

namespace AxiPlus.Web.Services;

public class AdminPortalApiService
{
    public string? LastError => _apiClient.LastError;
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of AdminPortalApiService.
    /// </summary>
    public AdminPortalApiService(AuthorizedApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves dashboard for AdminPortalApiService.
    /// </summary>
    public Task<AdminDashboardModel?> GetDashboardAsync()
    {
        return GetAsync<AdminDashboardModel>("api/admin-portal/dashboard");
    }

    /// <summary>
    /// Retrieves roles for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminRoleModel>> GetRolesAsync()
    {
        return GetListAsync<AdminRoleModel>("api/admin-portal/roles");
    }

    /// <summary>
    /// Retrieves users for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminUserModel>> GetUsersAsync()
    {
        return GetListAsync<AdminUserModel>("api/admin-portal/users");
    }

    /// <summary>
    /// Creates user for AdminPortalApiService.
    /// </summary>
    public Task<AdminUserModel?> CreateUserAsync(CreateAdminUserModel model)
    {
        return PostAsync<AdminUserModel>("api/admin-portal/users", model);
    }

    /// <summary>
    /// Updates user status for AdminPortalApiService.
    /// </summary>
    public Task<AdminUserModel?> UpdateUserStatusAsync(
        Guid userId,
        bool isActive)
    {
        return PostAsync<AdminUserModel>(
            $"api/admin-portal/users/{userId}/status",
            new UpdateUserStatusModel { IsActive = isActive });
    }

    /// <summary>
    /// Retrieves tracks for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminTrackModel>> GetTracksAsync()
    {
        return GetListAsync<AdminTrackModel>("api/admin-portal/tracks");
    }

    /// <summary>
    /// Creates track for AdminPortalApiService.
    /// </summary>
    public Task<AdminTrackModel?> CreateTrackAsync(CreateAdminTrackModel model)
    {
        return PostAsync<AdminTrackModel>("api/admin-portal/tracks", model);
    }

    /// <summary>
    /// Retrieves batches for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminBatchModel>> GetBatchesAsync()
    {
        return GetListAsync<AdminBatchModel>("api/admin-portal/batches");
    }

    /// <summary>
    /// Creates batch for AdminPortalApiService.
    /// </summary>
    public Task<AdminBatchModel?> CreateBatchAsync(CreateAdminBatchModel model)
    {
        return PostAsync<AdminBatchModel>("api/admin-portal/batches", model);
    }

    /// <summary>
    /// Updates batch mentors for AdminPortalApiService.
    /// </summary>
    public Task<AdminBatchModel?> UpdateBatchMentorsAsync(
        Guid batchId,
        UpdateAdminBatchMentorsModel model)
    {
        return PostAsync<AdminBatchModel>(
            $"api/admin-portal/batches/{batchId}/mentors",
            model);
    }

    /// <summary>
    /// Retrieves the weekly timetable for a batch.
    /// </summary>
    public Task<List<AdminBatchTimetableEntryModel>> GetBatchTimetableAsync(
        Guid batchId)
    {
        return GetListAsync<AdminBatchTimetableEntryModel>(
            $"api/admin-portal/batches/{batchId}/timetable");
    }

    /// <summary>
    /// Creates a timetable entry for a batch.
    /// </summary>
    public Task<AdminBatchTimetableEntryModel?> CreateBatchTimetableEntryAsync(
        Guid batchId,
        SaveAdminBatchTimetableEntryModel model)
    {
        return PostAsync<AdminBatchTimetableEntryModel>(
            $"api/admin-portal/batches/{batchId}/timetable",
            model);
    }

    /// <summary>
    /// Updates a timetable entry for a batch.
    /// </summary>
    public Task<AdminBatchTimetableEntryModel?> UpdateBatchTimetableEntryAsync(
        Guid batchId,
        Guid entryId,
        SaveAdminBatchTimetableEntryModel model)
    {
        return _apiClient.SendAsync<AdminBatchTimetableEntryModel>(
            HttpMethod.Put,
            $"api/admin-portal/batches/{batchId}/timetable/{entryId}",
            model);
    }

    /// <summary>
    /// Deletes a timetable entry for a batch.
    /// </summary>
    public Task<bool> DeleteBatchTimetableEntryAsync(
        Guid batchId,
        Guid entryId)
    {
        return SendAsync(
            HttpMethod.Delete,
            $"api/admin-portal/batches/{batchId}/timetable/{entryId}");
    }

    /// <summary>
    /// Retrieves administrator notifications.
    /// </summary>
    public Task<List<AdminNotificationModel>> GetNotificationsAsync(
        bool unreadOnly = false)
    {
        return GetListAsync<AdminNotificationModel>(
            $"api/admin-portal/notifications?unreadOnly={unreadOnly.ToString().ToLowerInvariant()}");
    }

    /// <summary>
    /// Marks one administrator notification as read.
    /// </summary>
    public Task<bool> MarkNotificationReadAsync(Guid notificationId)
    {
        return SendAsync(
            HttpMethod.Post,
            $"api/admin-portal/notifications/{notificationId}/read");
    }

    /// <summary>
    /// Marks every administrator notification as read.
    /// </summary>
    public Task<bool> MarkAllNotificationsReadAsync()
    {
        return SendAsync(HttpMethod.Post, "api/admin-portal/notifications/read-all");
    }

    /// <summary>
    /// Retrieves students for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminStudentModel>> GetStudentsAsync()
    {
        return GetListAsync<AdminStudentModel>("api/admin-portal/students");
    }

    /// <summary>
    /// Updates student billing status for AdminPortalApiService.
    /// </summary>
    public Task<AdminStudentModel?> UpdateStudentBillingStatusAsync(
        Guid studentId,
        BillingStatus status)
    {
        return PostAsync<AdminStudentModel>(
            $"api/admin-portal/students/{studentId}/billing-status",
            new UpdateAdminStudentBillingStatusModel { Status = status });
    }

    /// <summary>
    /// Updates student product access for AdminPortalApiService.
    /// </summary>
    public Task<AdminStudentModel?> UpdateStudentProductAccessAsync(
        Guid studentId,
        UpdateAdminStudentProductAccessModel model)
    {
        return PostAsync<AdminStudentModel>(
            $"api/admin-portal/students/{studentId}/product-access",
            model);
    }

    /// <summary>
    /// Retrieves modules for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminModuleModel>> GetModulesAsync()
    {
        return GetListAsync<AdminModuleModel>("api/admin-portal/modules");
    }

    /// <summary>
    /// Creates module for AdminPortalApiService.
    /// </summary>
    public Task<AdminModuleModel?> CreateModuleAsync(
        CreateAdminModuleModel model)
    {
        return PostAsync<AdminModuleModel>("api/admin-portal/modules", model);
    }

    /// <summary>
    /// Retrieves support tickets for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminSupportTicketModel>> GetSupportTicketsAsync()
    {
        return GetListAsync<AdminSupportTicketModel>(
            "api/admin-portal/support-tickets");
    }

    /// <summary>
    /// Retrieves assignment submissions for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminAssignmentSubmissionModel>>
        GetAssignmentSubmissionsAsync()
    {
        return GetListAsync<AdminAssignmentSubmissionModel>(
            "api/admin-portal/assignment-submissions");
    }

    /// <summary>
    /// Retrieves attendance discrepancies for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminAttendanceDiscrepancyModel>>
        GetAttendanceDiscrepanciesAsync()
    {
        return GetListAsync<AdminAttendanceDiscrepancyModel>(
            "api/admin-portal/attendance-discrepancies");
    }

    /// <summary>
    /// Retrieves payments for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminPaymentModel>> GetPaymentsAsync()
    {
        return GetListAsync<AdminPaymentModel>("api/admin-portal/payments");
    }

    /// <summary>
    /// Retrieves batch billing for AdminPortalApiService.
    /// </summary>
    public Task<List<AdminBatchBillingModel>> GetBatchBillingAsync()
    {
        return GetListAsync<AdminBatchBillingModel>(
            "api/admin-portal/batch-billing");
    }

    /// <summary>
    /// Retrieves axi forge problems for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeAdminProblemModel>> GetAxiForgeProblemsAsync()
    {
        return GetListAsync<AxiForgeAdminProblemModel>(
            "api/admin-portal/axiforge/problems");
    }

    /// <summary>
    /// Saves axi forge problem for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeAdminProblemModel?> SaveAxiForgeProblemAsync(
        SaveAxiForgeProblemModel model)
    {
        return PostAsync<AxiForgeAdminProblemModel>(
            "api/admin-portal/axiforge/problems",
            model);
    }

    /// <summary>
    /// Performs the archive axi forge problem operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ArchiveAxiForgeProblemAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/problems/{id}/archive");
    }

    /// <summary>
    /// Submits axi forge problem for approval for AdminPortalApiService.
    /// </summary>
    public Task<bool> SubmitAxiForgeProblemForApprovalAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/problems/{id}/submit-approval");
    }

    /// <summary>
    /// Performs the approve axi forge problem operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ApproveAxiForgeProblemAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/problems/{id}/approve");
    }

    /// <summary>
    /// Performs the reject axi forge problem operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> RejectAxiForgeProblemAsync(Guid id, string reason)
    {
        return PostNoContentAsync(
            $"api/admin-portal/axiforge/problems/{id}/reject",
            new AxiForgeApprovalActionModel { Reason = reason });
    }

    /// <summary>
    /// Deletes axi forge problem for AdminPortalApiService.
    /// </summary>
    public Task<bool> DeleteAxiForgeProblemAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/admin-portal/axiforge/problems/{id}");
    }

    /// <summary>
    /// Retrieves axi forge roadmaps for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeAdminRoadmapModel>> GetAxiForgeRoadmapsAsync()
    {
        return GetListAsync<AxiForgeAdminRoadmapModel>(
            "api/admin-portal/axiforge/roadmaps");
    }

    /// <summary>
    /// Saves axi forge roadmap for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeAdminRoadmapModel?> SaveAxiForgeRoadmapAsync(
        SaveAxiForgeRoadmapModel model)
    {
        return PostAsync<AxiForgeAdminRoadmapModel>(
            "api/admin-portal/axiforge/roadmaps",
            model);
    }

    /// <summary>
    /// Performs the archive axi forge roadmap operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ArchiveAxiForgeRoadmapAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/roadmaps/{id}/archive");
    }

    /// <summary>
    /// Submits axi forge roadmap for approval for AdminPortalApiService.
    /// </summary>
    public Task<bool> SubmitAxiForgeRoadmapForApprovalAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/roadmaps/{id}/submit-approval");
    }

    /// <summary>
    /// Performs the approve axi forge roadmap operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ApproveAxiForgeRoadmapAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/roadmaps/{id}/approve");
    }

    /// <summary>
    /// Performs the reject axi forge roadmap operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> RejectAxiForgeRoadmapAsync(Guid id, string reason)
    {
        return PostNoContentAsync(
            $"api/admin-portal/axiforge/roadmaps/{id}/reject",
            new AxiForgeApprovalActionModel { Reason = reason });
    }

    /// <summary>
    /// Deletes axi forge roadmap for AdminPortalApiService.
    /// </summary>
    public Task<bool> DeleteAxiForgeRoadmapAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/admin-portal/axiforge/roadmaps/{id}");
    }

    /// <summary>
    /// Retrieves axi forge assessments for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeAdminAssessmentModel>> GetAxiForgeAssessmentsAsync()
    {
        return GetListAsync<AxiForgeAdminAssessmentModel>(
            "api/admin-portal/axiforge/assessments");
    }

    /// <summary>
    /// Saves axi forge assessment for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeAdminAssessmentModel?> SaveAxiForgeAssessmentAsync(
        SaveAxiForgeAssessmentModel model)
    {
        return PostAsync<AxiForgeAdminAssessmentModel>(
            "api/admin-portal/axiforge/assessments",
            model);
    }

    /// <summary>
    /// Performs the archive axi forge assessment operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ArchiveAxiForgeAssessmentAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/assessments/{id}/archive");
    }

    /// <summary>
    /// Submits axi forge assessment for approval for AdminPortalApiService.
    /// </summary>
    public Task<bool> SubmitAxiForgeAssessmentForApprovalAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/assessments/{id}/submit-approval");
    }

    /// <summary>
    /// Performs the approve axi forge assessment operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> ApproveAxiForgeAssessmentAsync(Guid id)
    {
        return SendAsync(HttpMethod.Post, $"api/admin-portal/axiforge/assessments/{id}/approve");
    }

    /// <summary>
    /// Performs the reject axi forge assessment operation for AdminPortalApiService.
    /// </summary>
    public Task<bool> RejectAxiForgeAssessmentAsync(Guid id, string reason)
    {
        return PostNoContentAsync(
            $"api/admin-portal/axiforge/assessments/{id}/reject",
            new AxiForgeApprovalActionModel { Reason = reason });
    }

    /// <summary>
    /// Deletes axi forge assessment for AdminPortalApiService.
    /// </summary>
    public Task<bool> DeleteAxiForgeAssessmentAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/admin-portal/axiforge/assessments/{id}");
    }

    /// <summary>
    /// Retrieves axi forge lessons for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeLessonOptionModel>> GetAxiForgeLessonsAsync()
    {
        return GetListAsync<AxiForgeLessonOptionModel>(
            "api/admin-portal/axiforge/lessons");
    }

    /// <summary>
    /// Retrieves axi forge lesson mappings for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeLessonPracticeMappingModel>> GetAxiForgeLessonMappingsAsync()
    {
        return GetListAsync<AxiForgeLessonPracticeMappingModel>(
            "api/admin-portal/axiforge/lesson-mappings");
    }

    /// <summary>
    /// Saves axi forge lesson mapping for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeLessonPracticeMappingModel?> SaveAxiForgeLessonMappingAsync(
        SaveAxiForgeLessonPracticeMappingModel model)
    {
        return PostAsync<AxiForgeLessonPracticeMappingModel>(
            "api/admin-portal/axiforge/lesson-mappings",
            model);
    }

    /// <summary>
    /// Deletes axi forge lesson mapping for AdminPortalApiService.
    /// </summary>
    public Task<bool> DeleteAxiForgeLessonMappingAsync(Guid id)
    {
        return SendAsync(HttpMethod.Delete, $"api/admin-portal/axiforge/lesson-mappings/{id}");
    }

    /// <summary>
    /// Exports axi forge content for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeAdminImportExportModel?> ExportAxiForgeContentAsync()
    {
        return GetAsync<AxiForgeAdminImportExportModel>(
            "api/admin-portal/axiforge/export");
    }

    /// <summary>
    /// Imports axi forge content for AdminPortalApiService.
    /// </summary>
    public Task<bool> ImportAxiForgeContentAsync(AxiForgeAdminImportExportModel model)
    {
        return PostNoContentAsync("api/admin-portal/axiforge/import", model);
    }

    /// <summary>
    /// Retrieves axi forge audit for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeAdminAuditEntryModel>> GetAxiForgeAuditAsync()
    {
        return GetListAsync<AxiForgeAdminAuditEntryModel>(
            "api/admin-portal/axiforge/audit");
    }

    /// <summary>
    /// Retrieves axi forge taxonomy for AdminPortalApiService.
    /// </summary>
    public Task<List<AxiForgeTaxonomyItemModel>> GetAxiForgeTaxonomyAsync()
    {
        return GetListAsync<AxiForgeTaxonomyItemModel>(
            "api/admin-portal/axiforge/taxonomy");
    }

    /// <summary>
    /// Saves axi forge taxonomy for AdminPortalApiService.
    /// </summary>
    public Task<AxiForgeTaxonomyItemModel?> SaveAxiForgeTaxonomyAsync(
        SaveAxiForgeTaxonomyItemModel model)
    {
        return PostAsync<AxiForgeTaxonomyItemModel>(
            "api/admin-portal/axiforge/taxonomy",
            model);
    }

    /// <summary>
    /// Retrieves list for AdminPortalApiService.
    /// </summary>
    private async Task<List<T>> GetListAsync<T>(string url)
    {
        return await _apiClient.GetListAsync<T>(url);
    }

    /// <summary>
    /// Retrieves data for AdminPortalApiService.
    /// </summary>
    private Task<T?> GetAsync<T>(string url)
    {
        return _apiClient.GetAsync<T>(url);
    }

    /// <summary>
    /// Performs the post operation for AdminPortalApiService.
    /// </summary>
    private Task<T?> PostAsync<T>(string url, object body)
    {
        return _apiClient.PostAsync<T>(url, body);
    }

    /// <summary>
    /// Performs the post no content operation for AdminPortalApiService.
    /// </summary>
    private Task<bool> PostNoContentAsync(string url, object body)
    {
        return _apiClient.SendAsync(HttpMethod.Post, url, body);
    }

    /// <summary>
    /// Sends data for AdminPortalApiService.
    /// </summary>
    private Task<bool> SendAsync(HttpMethod method, string url)
    {
        return _apiClient.SendAsync(method, url);
    }
}
