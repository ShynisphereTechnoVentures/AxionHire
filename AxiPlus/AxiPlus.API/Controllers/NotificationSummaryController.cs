using System.Security.Claims;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/notifications/summary")]
[Authorize(Roles = "Student,Admin,SuperAdmin")]
public sealed class NotificationSummaryController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"))
            return Ok(new { unread = await db.AdminNotifications.CountAsync(x => !x.IsRead, ct), url = "/admin/dashboard" });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        return Ok(new { unread = await db.StudentNotifications.CountAsync(x => x.Student.UserId == userId && !x.IsRead, ct),
            url = "/student/notifications" });
    }
}
