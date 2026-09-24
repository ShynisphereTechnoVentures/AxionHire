using System.Security.Claims;
using AxiPlus.API.Services;
using Microsoft.AspNetCore.Mvc;
using AxiPlus.Application.Interfaces;
using System.Reflection;

namespace AxiPlus.API.Controllers;

[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin,SuperAdmin,MainMentor,AssistantMentor,Student")]
[Route("api/[controller]")]
public class LessonLiveClassController
    : ControllerBase
{
    private readonly StudentContentAccess _access;

    private readonly ILessonLiveClassService
        _service;

    /// <summary>
    /// Initializes a new instance of LessonLiveClassController.
    /// </summary>
    public LessonLiveClassController(
        ILessonLiveClassService service, StudentContentAccess access)
    {
        _service = service;
        _access = access;
    }

    /// <summary>
    /// Retrieves by lesson for LessonLiveClassController.
    /// </summary>
    [HttpGet("lesson/{lessonId}")]
    public async Task<IActionResult>
        GetByLesson(Guid lessonId)
    {
        if (User.IsInRole("Student") &&
            (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
             !await _access.CanAccessLessonAsync(User, userId, lessonId)))
            return Forbid();

        var result =
            await _service.GetByLessonAsync(
                lessonId);

        return Ok(result);
    }
}