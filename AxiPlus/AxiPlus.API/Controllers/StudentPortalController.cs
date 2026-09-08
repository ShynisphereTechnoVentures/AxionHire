using System.Reflection;
using System.Security.Claims;
using AxiPlus.Application.DTOs.StudentPortal;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/student-portal")]
public class StudentPortalController : ControllerBase
{
    private readonly IStudentPortalService _studentPortalService;

    /// <summary>
    /// Initializes a new instance of StudentPortalController.
    /// </summary>
    public StudentPortalController(
        IStudentPortalService studentPortalService)
    {
        _studentPortalService = studentPortalService;
    }

    /// <summary>
    /// Retrieves live classes for StudentPortalController.
    /// </summary>
    [HttpGet("live-classes")]
    public async Task<IActionResult> GetLiveClasses()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetLiveClassesAsync(email));
    }

    /// <summary>
    /// Retrieves recordings for StudentPortalController.
    /// </summary>
    [HttpGet("recordings")]
    public async Task<IActionResult> GetRecordings()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetRecordingsAsync(email));
    }

    /// <summary>
    /// Retrieves practice for StudentPortalController.
    /// </summary>
    [HttpGet("practice")]
    public async Task<IActionResult> GetPractice()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetPracticeAsync(email));
    }

    /// <summary>
    /// Retrieves the weekly timetable for the authenticated student's batch.
    /// </summary>
    [HttpGet("timetable")]
    public async Task<IActionResult> GetTimetable()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetTimetableAsync(email));
    }

    /// <summary>
    /// Retrieves notifications for StudentPortalController.
    /// </summary>
    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetNotificationsAsync(email));
    }

    /// <summary>
    /// Marks notification read for StudentPortalController.
    /// </summary>
    [HttpPost("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid id)
    {
        var email = GetEmail();

        if (string.IsNullOrWhiteSpace(email))
        {
            return Unauthorized();
        }

        var updated = await _studentPortalService
            .MarkNotificationReadAsync(email, id);

        return updated ? NoContent() : NotFound();
    }

    /// <summary>
    /// Retrieves support tickets for StudentPortalController.
    /// </summary>
    [HttpGet("support-tickets")]
    public async Task<IActionResult> GetSupportTickets()
    {
        var email = GetEmail();

        return string.IsNullOrWhiteSpace(email)
            ? Unauthorized()
            : Ok(await _studentPortalService.GetSupportTicketsAsync(email));
    }

    /// <summary>
    /// Creates support ticket for StudentPortalController.
    /// </summary>
    [HttpPost("support-tickets")]
    public async Task<IActionResult> CreateSupportTicket(
        CreateSupportTicketDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Subject) ||
            string.IsNullOrWhiteSpace(dto.Message))
        {
            return BadRequest("Subject and message are required.");
        }

        var email = GetEmail();

        if (string.IsNullOrWhiteSpace(email))
        {
            return Unauthorized();
        }

        var ticket = await _studentPortalService
            .CreateSupportTicketAsync(email, dto);

        return ticket == null ? NotFound() : Ok(ticket);
    }

    /// <summary>
    /// Retrieves email for StudentPortalController.
    /// </summary>
    private string? GetEmail()
    {
        return User.FindFirstValue(ClaimTypes.Email);
    }
}
