using AxiPlus.Application.DTOs.AdminPortal;
using AxiPlus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AxiPlus.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,SuperAdmin")]
[Route("api/admin-portal")]
public class AdminPortalController : ControllerBase
{
    private readonly IAdminPortalService _adminPortalService;

    /// <summary>
    /// Initializes a new instance of AdminPortalController.
    /// </summary>
    public AdminPortalController(IAdminPortalService adminPortalService)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.AdminPortalController");
        _adminPortalService = adminPortalService;
    }

    /// <summary>
    /// Retrieves dashboard for AdminPortalController.
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetDashboard");
        return Ok(await _adminPortalService.GetDashboardAsync());
    }

    /// <summary>
    /// Retrieves roles for AdminPortalController.
    /// </summary>
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetRoles");
        return Ok(await _adminPortalService.GetRolesAsync());
    }

    /// <summary>
    /// Retrieves users for AdminPortalController.
    /// </summary>
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetUsers");
        return Ok(await _adminPortalService.GetUsersAsync());
    }

    /// <summary>
    /// Creates user for AdminPortalController.
    /// </summary>
    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(CreateAdminUserDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.CreateUser");
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
        {
            Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.");
            return BadRequest("Name, email, and password are required.");
        }

        var user = await _adminPortalService.CreateUserAsync(dto);

        return user == null ? BadRequest("User could not be created.") : Ok(user);
    }

    /// <summary>
    /// Updates user status for AdminPortalController.
    /// </summary>
    [HttpPost("users/{userId:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid userId, UpdateUserStatusDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.UpdateUserStatus");
        var user = await _adminPortalService.UpdateUserStatusAsync(userId, dto);

        return user == null ? NotFound() : Ok(user);
    }

    /// <summary>
    /// Retrieves tracks for AdminPortalController.
    /// </summary>
    [HttpGet("tracks")]
    public async Task<IActionResult> GetTracks()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetTracks");
        return Ok(await _adminPortalService.GetTracksAsync());
    }

    /// <summary>
    /// Creates track for AdminPortalController.
    /// </summary>
    [HttpPost("tracks")]
    public async Task<IActionResult> CreateTrack(CreateAdminTrackDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.CreateTrack");
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            string.IsNullOrWhiteSpace(dto.Level) ||
            string.IsNullOrWhiteSpace(dto.BatchPrefix))
        {
            Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.");
            return BadRequest("Name, level, and batch prefix are required.");
        }

        var track = await _adminPortalService.CreateTrackAsync(dto);

        return track == null ? BadRequest("Track could not be created.") : Ok(track);
    }

    /// <summary>
    /// Retrieves batches for AdminPortalController.
    /// </summary>
    [HttpGet("batches")]
    public async Task<IActionResult> GetBatches()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetBatches");
        return Ok(await _adminPortalService.GetBatchesAsync());
    }

    /// <summary>
    /// Creates batch for AdminPortalController.
    /// </summary>
    [HttpPost("batches")]
    public async Task<IActionResult> CreateBatch(CreateAdminBatchDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.CreateBatch");
        if (string.IsNullOrWhiteSpace(dto.Name) ||
            dto.TrackId <= 0)
        {
            Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.");
            return BadRequest("Name and track are required.");
        }

        var batch = await _adminPortalService.CreateBatchAsync(dto);

        return batch == null ? BadRequest("Batch could not be created.") : Ok(batch);
    }

    /// <summary>
    /// Updates batch mentors for AdminPortalController.
    /// </summary>
    [HttpPost("batches/{batchId:guid}/mentors")]
    public async Task<IActionResult> UpdateBatchMentors(
        Guid batchId,
        UpdateAdminBatchMentorsDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.UpdateBatchMentors");
        var batch = await _adminPortalService.UpdateBatchMentorsAsync(
            batchId,
            dto);

        return batch == null ? NotFound() : Ok(batch);
    }

    /// <summary>
    /// Retrieves the weekly timetable for a batch.
    /// </summary>
    [HttpGet("batches/{batchId:guid}/timetable")]
    public async Task<IActionResult> GetBatchTimetable(Guid batchId)
    {
        return Ok(await _adminPortalService.GetBatchTimetableAsync(batchId));
    }

    /// <summary>
    /// Creates a timetable entry for a batch.
    /// </summary>
    [HttpPost("batches/{batchId:guid}/timetable")]
    public async Task<IActionResult> CreateBatchTimetableEntry(
        Guid batchId,
        SaveAdminBatchTimetableEntryDto dto)
    {
        var result = await _adminPortalService
            .CreateBatchTimetableEntryAsync(batchId, dto);

        return result.Succeeded
            ? Ok(result.Entry)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Updates a timetable entry owned by a batch.
    /// </summary>
    [HttpPut("batches/{batchId:guid}/timetable/{entryId:guid}")]
    public async Task<IActionResult> UpdateBatchTimetableEntry(
        Guid batchId,
        Guid entryId,
        SaveAdminBatchTimetableEntryDto dto)
    {
        var result = await _adminPortalService
            .UpdateBatchTimetableEntryAsync(batchId, entryId, dto);

        return result.Succeeded
            ? Ok(result.Entry)
            : BadRequest(result.Error);
    }

    /// <summary>
    /// Deletes a timetable entry owned by a batch.
    /// </summary>
    [HttpDelete("batches/{batchId:guid}/timetable/{entryId:guid}")]
    public async Task<IActionResult> DeleteBatchTimetableEntry(
        Guid batchId,
        Guid entryId)
    {
        var deleted = await _adminPortalService
            .DeleteBatchTimetableEntryAsync(batchId, entryId);

        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Retrieves persistent administrator notifications.
    /// </summary>
    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] bool unreadOnly = false)
    {
        return Ok(await _adminPortalService.GetNotificationsAsync(unreadOnly));
    }

    /// <summary>
    /// Marks one administrator notification as read.
    /// </summary>
    [HttpPost("notifications/{notificationId:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid notificationId)
    {
        var updated = await _adminPortalService
            .MarkNotificationReadAsync(notificationId);

        return updated ? NoContent() : NotFound();
    }

    /// <summary>
    /// Marks every administrator notification as read.
    /// </summary>
    [HttpPost("notifications/read-all")]
    public async Task<IActionResult> MarkAllNotificationsRead()
    {
        var updatedCount = await _adminPortalService
            .MarkAllNotificationsReadAsync();

        return Ok(new { updatedCount });
    }

    /// <summary>
    /// Retrieves students for AdminPortalController.
    /// </summary>
    [HttpGet("students")]
    public async Task<IActionResult> GetStudents()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetStudents");
        return Ok(await _adminPortalService.GetStudentsAsync());
    }

    /// <summary>
    /// Updates student billing status for AdminPortalController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/billing-status")]
    public async Task<IActionResult> UpdateStudentBillingStatus(
        Guid studentId,
        UpdateAdminStudentBillingStatusDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.UpdateStudentBillingStatus");
        var student = await _adminPortalService.UpdateStudentBillingStatusAsync(
            studentId,
            dto);

        return student == null ? NotFound() : Ok(student);
    }

    /// <summary>
    /// Updates student product access for AdminPortalController.
    /// </summary>
    [HttpPost("students/{studentId:guid}/product-access")]
    public async Task<IActionResult> UpdateStudentProductAccess(
        Guid studentId,
        UpdateAdminStudentProductAccessDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.UpdateStudentProductAccess");
        var student = await _adminPortalService.UpdateStudentProductAccessAsync(
            studentId,
            dto);

        return student == null ? NotFound() : Ok(student);
    }

    /// <summary>
    /// Retrieves modules for AdminPortalController.
    /// </summary>
    [HttpGet("modules")]
    public async Task<IActionResult> GetModules()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetModules");
        return Ok(await _adminPortalService.GetModulesAsync());
    }

    /// <summary>
    /// Creates module for AdminPortalController.
    /// </summary>
    [HttpPost("modules")]
    public async Task<IActionResult> CreateModule(CreateAdminModuleDto dto)
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.CreateModule");
        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.");
            return BadRequest("Title is required.");
        }

        var module = await _adminPortalService.CreateModuleAsync(dto);

        return module == null ? BadRequest("Module could not be created.") : Ok(module);
    }

    /// <summary>
    /// Retrieves support tickets for AdminPortalController.
    /// </summary>
    [HttpGet("support-tickets")]
    public async Task<IActionResult> GetSupportTickets()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetSupportTickets");
        return Ok(await _adminPortalService.GetSupportTicketsAsync());
    }

    /// <summary>
    /// Retrieves assignment submissions for AdminPortalController.
    /// </summary>
    [HttpGet("assignment-submissions")]
    public async Task<IActionResult> GetAssignmentSubmissions()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetAssignmentSubmissions");
        return Ok(await _adminPortalService.GetAssignmentSubmissionsAsync());
    }

    /// <summary>
    /// Retrieves attendance discrepancies for AdminPortalController.
    /// </summary>
    [HttpGet("attendance-discrepancies")]
    public async Task<IActionResult> GetAttendanceDiscrepancies()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetAttendanceDiscrepancies");
        return Ok(await _adminPortalService.GetAttendanceDiscrepanciesAsync());
    }

    /// <summary>
    /// Retrieves payments for AdminPortalController.
    /// </summary>
    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetPayments");
        return Ok(await _adminPortalService.GetPaymentsAsync());
    }

    /// <summary>
    /// Retrieves batch billing for AdminPortalController.
    /// </summary>
    [HttpGet("batch-billing")]
    public async Task<IActionResult> GetBatchBilling()
    {
        Console.WriteLine("Entered  -> AxiPlus.API.AdminPortalController.GetBatchBilling");
        return Ok(await _adminPortalService.GetBatchBillingAsync());
    }
}
