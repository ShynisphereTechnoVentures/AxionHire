using System.Security.Claims;
using AxiPlus.Application.DTOs.AcademicOperations;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController, Route("api/academic-operations"), Authorize(Roles = "MainMentor,AssistantMentor,Admin,SuperAdmin")]
public sealed class AcademicOperationsController(IAcademicOperationsService service) : ControllerBase
{
    /// <summary>
    /// Retrieves data for AcademicOperationsController.
    /// </summary>
    [HttpGet("students/{studentId:guid}")]
    public async Task<IActionResult> Get(Guid studentId, CancellationToken ct) { var x = await service.GetAsync(Actor(), IsAdmin(), studentId, ct); return x is null ? Forbid() : Ok(x); }
    /// <summary>
    /// Performs the state operation for AcademicOperationsController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/state")]
    public async Task<IActionResult> State(Guid studentId, TransitionAcademicStateDto dto, CancellationToken ct) => await Run(() => service.TransitionAsync(Actor(), IsAdmin(), studentId, dto, ct));
    /// <summary>
    /// Reviews data for AcademicOperationsController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/reviews")]
    public async Task<IActionResult> Review(Guid studentId, SavePerformanceReviewDto dto, CancellationToken ct) => await Run(() => service.AddReviewAsync(Actor(), IsAdmin(), studentId, dto, ct));
    /// <summary>
    /// Performs the recovery operation for AcademicOperationsController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/recovery-plans")]
    public async Task<IActionResult> Recovery(Guid studentId, SaveRecoveryPlanDto dto, CancellationToken ct) => await Run(() => service.CreateRecoveryPlanAsync(Actor(), IsAdmin(), studentId, dto, ct));
    /// <summary>
    /// Performs the recovery status operation for AcademicOperationsController.
    /// </summary>
    [HttpPatch("recovery-plans/{planId:guid}")]
    public async Task<IActionResult> RecoveryStatus(Guid planId, UpdateRecoveryPlanStatusDto dto, CancellationToken ct) { try { var x = await service.UpdateRecoveryStatusAsync(Actor(), IsAdmin(), planId, dto, ct); return x is null ? NotFound() : Ok(x); } catch (ArgumentException e) { return BadRequest(new { error = e.Message }); } }
    /// <summary>
    /// Performs the reallocate operation for AcademicOperationsController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/reallocate"), Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Reallocate(Guid studentId, ReallocateStudentDto dto, CancellationToken ct) => await Run(() => service.ReallocateAsync(Actor(), studentId, dto, ct));
    /// <summary>
    /// Performs the actor operation for AcademicOperationsController.
    /// </summary>
    private Guid Actor() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    /// <summary>
    /// Determines whether is admin for AcademicOperationsController.
    /// </summary>
    private bool IsAdmin() => User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
    /// <summary>
    /// Performs the run operation for AcademicOperationsController.
    /// </summary>
    private async Task<IActionResult> Run<T>(Func<Task<T>> action) { try { return Ok(await action()); } catch (UnauthorizedAccessException) { return Forbid(); } catch (ArgumentException e) { return BadRequest(new { error = e.Message }); } catch (InvalidOperationException e) { return Conflict(new { error = e.Message }); } }
}
