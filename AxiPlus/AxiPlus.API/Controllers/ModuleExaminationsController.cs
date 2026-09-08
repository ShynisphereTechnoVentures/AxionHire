using System.Security.Claims;
using AxiPlus.Application.DTOs.Examinations;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/module-examinations")]
public sealed class ModuleExaminationsController(IModuleExaminationService service) : ControllerBase
{
    /// <summary>
    /// Retrieves data for ModuleExaminationsController.
    /// </summary>
    [HttpGet("modules/{moduleId:int}")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Get(int moduleId, CancellationToken cancellationToken)
    {
        var userId = UserId();
        if (userId is null) return Unauthorized();
        var exam = await service.GetForStudentAsync(userId.Value, moduleId, cancellationToken);
        return exam is null ? NotFound() : Ok(exam);
    }

    /// <summary>
    /// Submits data for ModuleExaminationsController.
    /// </summary>
    [HttpPost("modules/{moduleId:int}/submit")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Submit(int moduleId, SubmitModuleExaminationDto request, CancellationToken cancellationToken)
    {
        var userId = UserId();
        if (userId is null) return Unauthorized();
        try
        {
            var result = await service.SubmitAsync(userId.Value, moduleId, request, cancellationToken);
            return result is null ? NotFound() : Ok(result);
        }
        catch (InvalidOperationException exception) { return Conflict(new { error = exception.Message }); }
    }

    /// <summary>
    /// Saves data for ModuleExaminationsController.
    /// </summary>
    [HttpPut]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Save(SaveModuleExaminationDto request, CancellationToken cancellationToken)
    {
        try { return Ok(await service.SaveAsync(request, cancellationToken)); }
        catch (ArgumentException exception) { return BadRequest(new { error = exception.Message }); }
    }

    /// <summary>
    /// Performs the user id operation for ModuleExaminationsController.
    /// </summary>
    private Guid? UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
