using AxiPlus.Application.DTOs.LessonLiveClasses;

namespace AxiPlus.Application.Interfaces;

public interface ILessonLiveClassService
{
    /// <summary>
    /// Retrieves by lesson for ILessonLiveClassService.
    /// </summary>
    Task<List<LessonLiveClassDto>>
        GetByLessonAsync(Guid lessonId);
}