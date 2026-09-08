using AxiPlus.Application.DTOs.LessonEditor;

namespace AxiPlus.Application.Interfaces;

public interface ILessonEditorService
{
    /// <summary>
    /// Retrieves lessons for ILessonEditorService.
    /// </summary>
    Task<List<LessonEditorListDto>> GetLessonsAsync();

    /// <summary>
    /// Retrieves lookups for ILessonEditorService.
    /// </summary>
    Task<LessonEditorLookupDto> GetLookupsAsync();

    /// <summary>
    /// Retrieves lesson for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> GetLessonAsync(Guid lessonId);

    /// <summary>
    /// Creates lesson for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> CreateLessonAsync(
        SaveLessonEditorDto dto,
        Guid? updatedByUserId);

    /// <summary>
    /// Updates lesson for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> UpdateLessonAsync(
        Guid lessonId,
        SaveLessonEditorDto dto,
        Guid? updatedByUserId);

    /// <summary>
    /// Performs the duplicate lesson operation for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> DuplicateLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId);

    /// <summary>
    /// Publishes lesson for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> PublishLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId);

    /// <summary>
    /// Performs the archive lesson operation for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> ArchiveLessonAsync(
        Guid lessonId,
        Guid? updatedByUserId);

    /// <summary>
    /// Creates new version for ILessonEditorService.
    /// </summary>
    Task<LessonEditorDetailDto?> CreateNewVersionAsync(
        Guid lessonId,
        CreateLessonVersionDto dto,
        Guid? updatedByUserId);
}
