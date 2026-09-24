using AxiPlus.Web.Models;

namespace AxiPlus.Web.Services;

public class LessonLiveClassApiService(AuthorizedApiClient apiClient)
{
    public Task<List<LessonLiveClassModel>> GetByLessonAsync(Guid lessonId) =>
        apiClient.GetListAsync<LessonLiveClassModel>($"api/lessonliveclass/lesson/{lessonId}");
}