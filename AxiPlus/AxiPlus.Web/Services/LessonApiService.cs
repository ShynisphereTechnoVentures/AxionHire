using System.Net.Http.Json;
using AxiPlus.Web.Models;
using AxiPlus.Web.Models.Modules;

namespace AxiPlus.Web.Services;

public class LessonApiService
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _apiClient;

    /// <summary>
    /// Initializes a new instance of LessonApiService.
    /// </summary>
    public LessonApiService(
        HttpClient httpClient,
        AuthorizedApiClient apiClient)
    {
        _httpClient = httpClient;
        _apiClient = apiClient;
    }

    /// <summary>
    /// Retrieves lessons by module for LessonApiService.
    /// </summary>
    public async Task<List<LessonModel>> GetLessonsByModuleAsync(int moduleId)
    {
        var module = await _apiClient.GetAsync<ModuleDetailsModel>(
            $"api/module/student/me/details/{moduleId}");
        return module?.Lessons.Select(x => new LessonModel
        {
            Id = x.LessonId, ModuleId = moduleId, Title = x.Title, Order = x.Order
        }).ToList() ?? new List<LessonModel>();
    }

    /// <summary>
    /// Retrieves by id for LessonApiService.
    /// </summary>
    public async Task<LessonModel?> GetByIdAsync(Guid id)
    {
        return await _apiClient.GetAsync<LessonModel>($"api/lesson/{id}");
    }

    /// <summary>
    /// Retrieves lesson details for LessonApiService.
    /// </summary>
    public async Task<LessonDetailsModel?> GetLessonDetailsAsync(Guid lessonId)
    {
        return await _apiClient.GetAsync<LessonDetailsModel>(
            $"api/lesson/student/me/details/{lessonId}");
    }

    /// <summary>
    /// Starts lesson for LessonApiService.
    /// </summary>
    public async Task StartLessonAsync(Guid lessonId)
    {
        await _apiClient.SendAsync(
            HttpMethod.Post,
            $"api/lesson/student/me/start/{lessonId}");
    }

    /// <summary>
    /// Completes lesson for LessonApiService.
    /// </summary>
    public async Task CompleteLessonAsync(Guid lessonId)
    {
        await _apiClient.SendAsync(
            HttpMethod.Post,
            $"api/lesson/student/me/complete/{lessonId}");
    }

    /// <summary>
    /// Marks block reviewed for LessonApiService.
    /// </summary>
    public async Task<List<string>> MarkBlockReviewedAsync(
        Guid lessonId,
        string blockId)
    {
        var reviewedBlockIds = await _apiClient.PostAsync<List<string>>(
            $"api/lesson/student/me/review-block/{lessonId}",
            new { BlockId = blockId });

        return reviewedBlockIds ?? new List<string>();
    }

}
