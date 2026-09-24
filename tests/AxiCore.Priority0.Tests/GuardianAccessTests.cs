using System.Security.Claims;
using System.Text.Json;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.API.Controllers;
using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public sealed class GuardianAccessTests
{
    [Fact]
    public async Task Guardian_sees_only_active_links_and_no_grades_or_billing()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var core = new AxiCoreDbContext(new DbContextOptionsBuilder<AxiCoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var guardian = new AxiCoreUser { Email = "guardian@test.invalid", IsActive = true };
        core.Users.Add(guardian); await core.SaveChangesAsync();
        var allowed = new Student { FullName = "Linked student" };
        var revoked = new Student { FullName = "Revoked student" };
        var other = new Student { FullName = "Another guardian student" };
        db.AddRange(allowed, revoked, other);
        var link = new GuardianStudentLink { GuardianUserId = guardian.Id, Student = allowed };
        db.AddRange(link,
            new GuardianStudentLink { GuardianUserId = guardian.Id, Student = revoked, RevokedAt = DateTime.UtcNow },
            new GuardianStudentLink { GuardianUserId = Guid.NewGuid(), Student = other });
        await db.SaveChangesAsync();
        var controller = new GuardianController(db, core) { ControllerContext = new ControllerContext
        { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, guardian.Id.ToString())], "test")) } } };
        var result = Assert.IsType<OkObjectResult>(await controller.Students(default));
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
        var row = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal("Linked student", row.GetProperty("FullName").GetString());
        Assert.Equal(new[] { "FullName", "StudentId", "attendedSessions", "completedModules", "progressPercentage", "recordedSessions", "totalModules" },
            row.EnumerateObject().Select(x => x.Name).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        link.RevokedAt = DateTime.UtcNow; await db.SaveChangesAsync();
        result = Assert.IsType<OkObjectResult>(await controller.Students(default));
        using var afterRevoke = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
        Assert.Empty(afterRevoke.RootElement.EnumerateArray());
        guardian.IsActive = false; await core.SaveChangesAsync();
        Assert.IsType<ForbidResult>(await controller.Students(default));
    }

    [Fact]
    public async Task Guardian_link_requires_explicit_consent_before_accessing_accounts()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var core = new AxiCoreDbContext(new DbContextOptionsBuilder<AxiCoreDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var controller = new GuardianController(db, core);
        Assert.IsType<BadRequestObjectResult>(await controller.Link(new(Guid.NewGuid(), "guardian@test.invalid", false, "Consent record 123"), default));
        Assert.Empty(db.GuardianStudentLinks);
    }
}
