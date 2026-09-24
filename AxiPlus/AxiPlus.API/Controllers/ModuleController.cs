using AxiPlus.API.Services;
using System.Reflection;
using System.Security.Claims;
using AxiPlus.Application.DTOs.Modules;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ModuleController : ControllerBase
{
    private readonly IModuleService _moduleService;
    private readonly StudentContentAccess _access;

    /// <summary>
    /// Initializes a new instance of ModuleController.
    /// </summary>
    public ModuleController(IModuleService moduleService, StudentContentAccess access)
    {
        _moduleService = moduleService;
        _access = access;
    }

    /// <summary>
    /// Retrieves all for ModuleController.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var modules = await _moduleService.GetAllAsync();

        return Ok(modules);
    }

    /// <summary>
    /// Retrieves by id for ModuleController.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var module = await _moduleService.GetByIdAsync(id);

        if (module == null)
        {
            return NotFound();
        }

        return Ok(module);
    }

    /// <summary>
    /// Creates data for ModuleController.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Create(CreateModuleDto dto)
    {
        var created = await _moduleService.CreateAsync(dto);

        return Ok(created);
    }

    /// <summary>
    /// Deletes data for ModuleController.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _moduleService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Retrieves my student modules for ModuleController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpGet("student/me")]
    public async Task<IActionResult> GetMyStudentModules()
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        var modules =
            await _moduleService
                .GetStudentModulesAsync(studentUserId.Value);

        return Ok(modules);
    }

    /// <summary>
    /// Retrieves student modules for ModuleController.
    /// </summary>
    [Authorize]
    [HttpGet("student/{studentUserId:guid}")]
    public async Task<IActionResult> GetStudentModules(Guid studentUserId)
    {
        if (!await _access.CanActOnStudentAsync(User, studentUserId))
        {
            return Forbid();
        }

        var modules =
            await _moduleService
                .GetStudentModulesAsync(studentUserId);

        return Ok(modules);
    }

    /// <summary>
    /// Retrieves my details for ModuleController.
    /// </summary>
    [Authorize(Roles = "Student")]
    [HttpGet("student/me/details/{moduleId:int}")]
    public async Task<IActionResult> GetMyDetails(int moduleId)
    {
        var studentUserId = GetUserId();

        if (studentUserId == null)
        {
            return Unauthorized();
        }

        if (!await _access.CanAccessModuleAsync(User, studentUserId.Value, moduleId)) return Forbid();

        var result =
            await _moduleService
                .GetModuleDetailsAsync(
                    studentUserId.Value,
                    moduleId);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves details for ModuleController.
    /// </summary>
    [Authorize]
    [HttpGet("student/{studentUserId:guid}/details/{moduleId:int}")]
    public async Task<IActionResult> GetDetails(
        Guid studentUserId,
        int moduleId)
    {
        if (!await _access.CanActOnStudentAsync(User, studentUserId))
        {
            return Forbid();
        }

        if (!await _access.CanAccessModuleAsync(User, studentUserId, moduleId)) return Forbid();

        var result =
            await _moduleService
                .GetModuleDetailsAsync(
                    studentUserId,
                    moduleId);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves user id for ModuleController.
    /// </summary>
    private Guid? GetUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(userId, out var id)
            ? id
            : null;
    }

    /// <summary>
    /// Determines whether can access student for ModuleController.
    /// </summary>
}
