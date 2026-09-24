using AxiPlus.API.Services;
using System.Reflection;
using System.Security.Claims;
using AxiPlus.Application.DTOs.Lessons;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LessonController : ControllerBase
{
    private readonly ILessonService _lessonService;
    private readonly StudentContentAccess _access;

    /// <summary>
    /// Initializes a new instance of LessonController.
    /// </summary>
    public LessonController(ILessonService lessonService, StudentContentAccess access)
    {
        _lessonService = lessonService;
        _access = access;
    }

    /// <summary>
    /// Retrieves by module for LessonController.
    /// </summary>
    [HttpGet("module/{moduleId:int}")]
    [Authorize(Roles = "Admin,SuperAdmin,MainMentor,AssistantMentor")]
    public async Task<IActionResult> GetByModule(int moduleId)
    {
        var lessons = await _lessonService.GetByModuleAsync(moduleId);

        return Ok(lessons);
    }

    /// <summary>
    /// Retrieves by id for LessonController.
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,SuperAdmin,MainMentor,AssistantMentor")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var lesson = await _lessonService.GetByIdAsync(id);

        if (lesson == null)
        {
            return NotFound();
        }

        return Ok(lesson);
    }

    /// <summary>
    /// Creates data for LessonController.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Create(CreateLessonDto dto)
    {
        var lesson = await _lessonService.CreateAsync(dto);

        return Ok(lesson);
    }

    /// <summary>
    /// Retrieves my details for LessonController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpGet("student/me/details/{lessonId:guid}")]
    public async Task<IActionResult> GetMyDetails(Guid lessonId)
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        if (!await _access.CanAccessLessonAsync(User, studentUserId.Value, lessonId)) return Forbid();

        var result =
            await _lessonService
                .GetLessonDetailsAsync(
                    studentUserId.Value,
                    lessonId);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves details for LessonController.
    /// </summary>
    [Authorize]
    [HttpGet("student/{studentUserId:guid}/details/{lessonId:guid}")]
    public async Task<IActionResult> GetDetails(
        Guid studentUserId,
        Guid lessonId)
    {
        if (!await _access.CanAccessLessonAsync(User, studentUserId, lessonId))
        {
            return Forbid();
        }

        var result =
            await _lessonService
                .GetLessonDetailsAsync(
                    studentUserId,
                    lessonId);

        return Ok(result);
    }

    /// <summary>
    /// Starts mine for LessonController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpPost("student/me/start/{lessonId:guid}")]
    public async Task<IActionResult> StartMine(Guid lessonId)
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        if (!await _access.CanAccessLessonAsync(User, studentUserId.Value, lessonId)) return Forbid();

        await _lessonService.StartLessonAsync(
            studentUserId.Value,
            lessonId);

        return NoContent();
    }

    /// <summary>
    /// Starts data for LessonController.
    /// </summary>
    [Authorize]
    [HttpPost("student/{studentUserId:guid}/start/{lessonId:guid}")]
    public async Task<IActionResult> Start(
        Guid studentUserId,
        Guid lessonId)
    {
        if (!await _access.CanAccessLessonAsync(User, studentUserId, lessonId))
        {
            return Forbid();
        }

        await _lessonService.StartLessonAsync(studentUserId, lessonId);

        return NoContent();
    }

    /// <summary>
    /// Completes mine for LessonController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpPost("student/me/complete/{lessonId:guid}")]
    public async Task<IActionResult> CompleteMine(Guid lessonId)
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        if (!await _access.CanAccessLessonAsync(User, studentUserId.Value, lessonId)) return Forbid();

        await _lessonService.CompleteLessonAsync(
            studentUserId.Value,
            lessonId);

        return NoContent();
    }

    /// <summary>
    /// Reviews block mine for LessonController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpPost("student/me/review-block/{lessonId:guid}")]
    public async Task<IActionResult> ReviewBlockMine(
        Guid lessonId,
        ReviewLessonBlockDto dto)
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(dto.BlockId))
        {
            return BadRequest("Block id is required.");
        }

        if (!await _access.CanAccessLessonAsync(User, studentUserId.Value, lessonId)) return Forbid();

        var reviewedBlockIds =
            await _lessonService.MarkBlockReviewedAsync(
                studentUserId.Value,
                lessonId,
                dto.BlockId);

        return Ok(reviewedBlockIds);
    }

    /// <summary>
    /// Completes data for LessonController.
    /// </summary>
    [Authorize]
    [HttpPost("student/{studentUserId:guid}/complete/{lessonId:guid}")]
    public async Task<IActionResult> Complete(
        Guid studentUserId,
        Guid lessonId)
    {
        if (!await _access.CanAccessLessonAsync(User, studentUserId, lessonId))
        {
            return Forbid();
        }

        await _lessonService.CompleteLessonAsync(studentUserId, lessonId);

        return NoContent();
    }

    /// <summary>
    /// Retrieves user id for LessonController.
    /// </summary>
    private Guid? GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userId, out var id)
            ? id
            : null;
    }

    /// <summary>
    /// Determines whether can access student for LessonController.
    /// </summary>
}
