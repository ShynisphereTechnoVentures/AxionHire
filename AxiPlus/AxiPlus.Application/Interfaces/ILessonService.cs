using AxiPlus.Application.DTOs.Lessons;

namespace AxiPlus.Application.Interfaces;

public interface ILessonService
{
    /// <summary>
    /// Retrieves by module for ILessonService.
    /// </summary>
    Task<List<LessonDto>> GetByModuleAsync(int moduleId);

    /// <summary>
    /// Retrieves by id for ILessonService.
    /// </summary>
    Task<LessonDto?> GetByIdAsync(Guid id);

    /// <summary>
    /// Creates data for ILessonService.
    /// </summary>
    Task<LessonDto> CreateAsync(CreateLessonDto dto);

    /// <summary>
    /// Retrieves lesson details for ILessonService.
    /// </summary>
    Task<LessonDetailsDto> GetLessonDetailsAsync(Guid studentUserId, Guid lessonId);

    /// <summary>
    /// Starts lesson for ILessonService.
    /// </summary>
    Task StartLessonAsync(Guid studentUserId, Guid lessonId);

    /// <summary>
    /// Completes lesson for ILessonService.
    /// </summary>
    Task CompleteLessonAsync(Guid studentUserId, Guid lessonId);

    /// <summary>
    /// Marks block reviewed for ILessonService.
    /// </summary>
    Task<List<string>> MarkBlockReviewedAsync(
        Guid studentUserId,
        Guid lessonId,
        string blockId);

}
