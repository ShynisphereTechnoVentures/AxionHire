using System.Security.Claims;
using AxiPlus.Application.DTOs.LessonEditor;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,SuperAdmin,AssistantMentor")]
[Route("api/lesson-editor")]
public class LessonEditorController : ControllerBase
{
    private readonly ILessonEditorService _lessonEditorService;

    /// <summary>
    /// Initializes a new instance of LessonEditorController.
    /// </summary>
    public LessonEditorController(ILessonEditorService lessonEditorService)
    {
        _lessonEditorService = lessonEditorService;
    }

    /// <summary>
    /// Retrieves lessons for LessonEditorController.
    /// </summary>
    [HttpGet("lessons")]
    public async Task<IActionResult> GetLessons()
    {
        return Ok(await _lessonEditorService.GetLessonsAsync());
    }

    /// <summary>
    /// Retrieves lookups for LessonEditorController.
    /// </summary>
    [HttpGet("lookups")]
    public async Task<IActionResult> GetLookups()
    {
        return Ok(await _lessonEditorService.GetLookupsAsync());
    }

    /// <summary>
    /// Retrieves lesson for LessonEditorController.
    /// </summary>
    [HttpGet("lessons/{lessonId:guid}")]
    public async Task<IActionResult> GetLesson(Guid lessonId)
    {
        var lesson = await _lessonEditorService.GetLessonAsync(lessonId);
        return lesson == null ? NotFound() : Ok(lesson);
    }

    /// <summary>
    /// Creates lesson for LessonEditorController.
    /// </summary>
    [HttpPost("lessons")]
    public async Task<IActionResult> CreateLesson(SaveLessonEditorDto dto)
    {
        var lesson = await _lessonEditorService.CreateLessonAsync(
            dto,
            GetCurrentUserId());

        return lesson == null ? BadRequest("Lesson could not be created.") : Ok(lesson);
    }

    /// <summary>
    /// Updates lesson for LessonEditorController.
    /// </summary>
    [HttpPost("lessons/{lessonId:guid}")]
    public async Task<IActionResult> UpdateLesson(
        Guid lessonId,
        SaveLessonEditorDto dto)
    {
        var lesson = await _lessonEditorService.UpdateLessonAsync(
            lessonId,
            dto,
            GetCurrentUserId());

        return lesson == null ? BadRequest("Lesson could not be updated.") : Ok(lesson);
    }

    /// <summary>
    /// Performs the duplicate lesson operation for LessonEditorController.
    /// </summary>
    [HttpPost("lessons/{lessonId:guid}/duplicate")]
    public async Task<IActionResult> DuplicateLesson(Guid lessonId)
    {
        var lesson = await _lessonEditorService.DuplicateLessonAsync(
            lessonId,
            GetCurrentUserId());

        return lesson == null ? NotFound() : Ok(lesson);
    }

    /// <summary>
    /// Publishes lesson for LessonEditorController.
    /// </summary>
    [HttpPost("lessons/{lessonId:guid}/publish")]
    public async Task<IActionResult> PublishLesson(Guid lessonId)
    {
        var lesson = await _lessonEditorService.PublishLessonAsync(
            lessonId,
            GetCurrentUserId());

        return lesson == null ? NotFound() : Ok(lesson);
    }

    /// <summary>
    /// Performs the archive lesson operation for LessonEditorController.
    /// </summary>
    [HttpPost("lessons/{lessonId:guid}/archive")]
    public async Task<IActionResult> ArchiveLesson(Guid lessonId)
    {
        var lesson = await _lessonEditorService.ArchiveLessonAsync(
            lessonId,
            GetCurrentUserId());

        return lesson == null ? NotFound() : Ok(lesson);
    }

    /// <summary>
    /// Creates new version for LessonEditorController.
    /// </summary>
    [HttpPost("lessons/{lessonId:guid}/new-version")]
    public async Task<IActionResult> CreateNewVersion(
        Guid lessonId,
        CreateLessonVersionDto dto)
    {
        var lesson = await _lessonEditorService.CreateNewVersionAsync(
            lessonId,
            dto,
            GetCurrentUserId());

        return lesson == null ? NotFound() : Ok(lesson);
    }

    /// <summary>
    /// Retrieves current user id for LessonEditorController.
    /// </summary>
    private Guid? GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(userId, out var parsed)
            ? parsed
            : null;
    }
}
