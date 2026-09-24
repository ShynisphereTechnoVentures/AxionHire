using System.Security.Claims;
using AxiCore.Persistence;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/guardians")]
public sealed class GuardianController(AppDbContext db, AxiCoreDbContext core) : ControllerBase
{
    [HttpGet("links")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Links(CancellationToken ct) => Ok(await db.GuardianStudentLinks.AsNoTracking()
        .OrderByDescending(x => x.CreatedAt).Take(200)
        .Select(x => new { x.Id, x.GuardianUserId, x.StudentId, studentName = x.Student.FullName,
            x.ConsentReference, x.ConsentedAt, x.RevokedAt }).ToListAsync(ct));

    [HttpPost("links")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Link(LinkGuardian request, CancellationToken ct)
    {
        if (!request.ConsentConfirmed || string.IsNullOrWhiteSpace(request.ConsentReference) ||
            request.ConsentReference.Trim().Length is < 10 or > 500 || string.IsNullOrWhiteSpace(request.GuardianEmail))
            return BadRequest(new { message = "Record consent and a reference of 10–500 characters before granting access." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)) return Unauthorized();
        if (!await db.Students.AnyAsync(x => x.Id == request.StudentId, ct)) return NotFound();
        var email = request.GuardianEmail.Trim().ToLowerInvariant();
        var guardian = await core.Users.SingleOrDefaultAsync(x => x.Email.ToLower() == email && x.IsActive, ct);
        if (guardian is null || !await core.UserRoles.AnyAsync(x => x.UserId == guardian.Id && x.Role.Name == "Guardian", ct))
            return BadRequest(new { message = "A SuperAdmin must first create an active Guardian account using the Users screen." });
        if (await db.GuardianStudentLinks.AnyAsync(x => x.StudentId == request.StudentId && x.GuardianUserId == guardian.Id && x.RevokedAt == null, ct))
            return Conflict(new { message = "An active link already exists." });
        db.GuardianStudentLinks.Add(new GuardianStudentLink
        {
            GuardianUserId = guardian.Id, StudentId = request.StudentId, GrantedByUserId = adminId,
            ConsentReference = request.ConsentReference.Trim(), ConsentedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Guardian linked after recorded consent." });
    }

    [HttpDelete("links/{id:guid}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId)) return Unauthorized();
        var link = await db.GuardianStudentLinks.FindAsync([id], ct);
        if (link is null) return NotFound();
        link.RevokedAt ??= DateTime.UtcNow;
        link.RevokedByUserId ??= adminId;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("me/students")]
    [Authorize(Roles = "Guardian")]
    public async Task<IActionResult> Students(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var guardianId)) return Unauthorized();
        if (!await core.Users.AnyAsync(x => x.Id == guardianId && x.IsActive, ct)) return Forbid();
        var linked = await db.GuardianStudentLinks.AsNoTracking()
            .Where(x => x.GuardianUserId == guardianId && x.RevokedAt == null)
            .Select(x => new { x.StudentId, x.Student.FullName }).Distinct().ToListAsync(ct);
        var ids = linked.Select(x => x.StudentId).ToArray();
        var progress = await db.StudentModules.AsNoTracking().Where(x => ids.Contains(x.StudentId))
            .Select(x => new { x.StudentId, x.ProgressPercentage, x.IsCompleted }).ToListAsync(ct);
        var attendance = await db.Attendances.AsNoTracking().Where(x => ids.Contains(x.StudentId))
            .Select(x => new { x.StudentId, x.Status }).ToListAsync(ct);
        return Ok(linked.Select(x => new
        {
            x.StudentId, x.FullName,
            progressPercentage = progress.Where(p => p.StudentId == x.StudentId).Select(p => p.ProgressPercentage).DefaultIfEmpty(0).Average(),
            completedModules = progress.Count(p => p.StudentId == x.StudentId && p.IsCompleted),
            totalModules = progress.Count(p => p.StudentId == x.StudentId),
            attendedSessions = attendance.Count(a => a.StudentId == x.StudentId && a.Status != AttendanceStatus.Absent),
            recordedSessions = attendance.Count(a => a.StudentId == x.StudentId)
        }));
    }
}

public sealed record LinkGuardian(Guid StudentId, string GuardianEmail, bool ConsentConfirmed, string ConsentReference);
