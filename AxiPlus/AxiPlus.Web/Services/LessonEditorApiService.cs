using AxiPlus.Web.Models.LessonEditor;

namespace AxiPlus.Web.Services;

public class LessonEditorApiService
{
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of LessonEditorApiService.
    /// </summary>
    public LessonEditorApiService(AuthorizedApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves lessons for LessonEditorApiService.
    /// </summary>
    public Task<List<LessonEditorListModel>> GetLessonsAsync()
    {
        return _apiClient.GetListAsync<LessonEditorListModel>(
            "api/lesson-editor/lessons");
    }

    /// <summary>
    /// Retrieves lookups for LessonEditorApiService.
    /// </summary>
    public async Task<LessonEditorLookupModel> GetLookupsAsync()
    {
        return await _apiClient.GetAsync<LessonEditorLookupModel>(
            "api/lesson-editor/lookups") ?? new LessonEditorLookupModel();
    }

    /// <summary>
    /// Retrieves lesson for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> GetLessonAsync(Guid lessonId)
    {
        return _apiClient.GetAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}");
    }

    /// <summary>
    /// Creates lesson for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> CreateLessonAsync(
        SaveLessonEditorModel model)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            "api/lesson-editor/lessons",
            model);
    }

    /// <summary>
    /// Updates lesson for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> UpdateLessonAsync(
        Guid lessonId,
        SaveLessonEditorModel model)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}",
            model);
    }

    /// <summary>
    /// Performs the duplicate lesson operation for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> DuplicateLessonAsync(Guid lessonId)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}/duplicate",
            new { });
    }

    /// <summary>
    /// Publishes lesson for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> PublishLessonAsync(Guid lessonId)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}/publish",
            new { });
    }

    /// <summary>
    /// Performs the archive lesson operation for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> ArchiveLessonAsync(Guid lessonId)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}/archive",
            new { });
    }

    /// <summary>
    /// Creates new version for LessonEditorApiService.
    /// </summary>
    public Task<LessonEditorDetailModel?> CreateNewVersionAsync(
        Guid lessonId,
        CreateLessonVersionModel model)
    {
        return _apiClient.PostAsync<LessonEditorDetailModel>(
            $"api/lesson-editor/lessons/{lessonId}/new-version",
            model);
    }
}
