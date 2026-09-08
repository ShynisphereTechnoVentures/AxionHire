using System.Security.Claims;
using AxiPlus.Application.DTOs.CareerLifecycle;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace AxiPlus.API.Controllers;
[ApiController, Route("api/career")]
public sealed class CareerLifecycleController(ICareerLifecycleService service) : ControllerBase
{
    /// <summary>
    /// Performs the opportunities operation for CareerLifecycleController.
    /// </summary>
    [HttpGet("opportunities/{kind}")] public async Task<IActionResult> Opportunities(string kind, CancellationToken ct) => Ok(await service.OpportunitiesAsync(kind, ct));
    /// <summary>
    /// Applies data for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Student"), HttpPost("opportunities/{kind}/{id:guid}/apply")] public async Task<IActionResult> Apply(string kind, Guid id, CancellationToken ct) => await Run(() => service.ApplyAsync(Actor(), kind, id, ct));
    /// <summary>
    /// Performs the mine operation for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Student"), HttpGet("applications/mine")] public async Task<IActionResult> Mine(CancellationToken ct) => Ok(await service.MyApplicationsAsync(Actor(), ct));
    /// <summary>
    /// Performs the certificates operation for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Student"), HttpGet("certificates/mine")] public async Task<IActionResult> Certificates(CancellationToken ct) => Ok(await service.MyCertificatesAsync(Actor(), ct));
    /// <summary>
    /// Verifies data for CareerLifecycleController.
    /// </summary>
    [AllowAnonymous, HttpGet("certificates/verify/{code}")] public async Task<IActionResult> Verify(string code, CancellationToken ct) { var x = await service.VerifyAsync(code, ct); return x is null ? NotFound() : Ok(x); }
    /// <summary>
    /// Saves data for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin"), HttpPost("opportunities/{kind}")] public async Task<IActionResult> Save(string kind, SaveOpportunityDto dto, CancellationToken ct) => await Run(() => service.SaveOpportunityAsync(kind, null, dto, ct));
    /// <summary>
    /// Saves data for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin"), HttpPut("opportunities/{kind}/{id:guid}")] public async Task<IActionResult> Save(string kind, Guid id, SaveOpportunityDto dto, CancellationToken ct) => await Run(() => service.SaveOpportunityAsync(kind, id, dto, ct));
    /// <summary>
    /// Updates data for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin,MainMentor"), HttpPatch("applications/{kind}/{id:guid}")] public async Task<IActionResult> Update(string kind, Guid id, UpdateCareerApplicationDto dto, CancellationToken ct) { var x = await service.UpdateApplicationAsync(kind, id, dto, ct); return x is null ? NotFound() : Ok(x); }
    /// <summary>
    /// Performs the issue operation for CareerLifecycleController.
    /// </summary>
    [Authorize(Roles = "Admin,SuperAdmin"), HttpPost("certificates")] public async Task<IActionResult> Issue(IssueCertificateDto dto, CancellationToken ct) => await Run(() => service.IssueCertificateAsync(dto, ct));
    /// <summary>
    /// Performs the actor operation for CareerLifecycleController.
    /// </summary>
    private Guid Actor() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!); /// <summary>
                                                                                         /// Performs the run operation for CareerLifecycleController.
                                                                                         /// </summary>
    private async Task<IActionResult> Run<T>(Func<Task<T>> f) { try { return Ok(await f()); } catch (ArgumentException e) { return BadRequest(new { error = e.Message }); } catch (InvalidOperationException e) { return Conflict(new { error = e.Message }); } }
}