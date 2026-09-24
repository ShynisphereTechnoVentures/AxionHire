using System.Security.Claims;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.API.Services;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiCore.Priority0.Tests;

public sealed class StudentContentAccessTests
{
    [Fact]
    public async Task Student_needs_an_unlocked_module_active_product_and_unexpired_billing()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await using var core = new AxiCoreDbContext(new DbContextOptionsBuilder<AxiCoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var userId = Guid.NewGuid();
        var student = new Student { Id = Guid.NewGuid(), UserId = userId };
        var billing = new StudentBillingAccount
        {
            StudentId = student.Id, Student = student, Status = BillingStatus.PaymentDue,
            GraceEndsAt = DateTime.UtcNow.AddDays(1)
        };
        student.BillingAccount = billing;
        var module = new StudentModule
        {
            Id = Guid.NewGuid(), Student = student, StudentId = student.Id, ModuleId = 7,
            IsUnlocked = true, Status = ModuleStatus.Active
        };
        db.StudentModules.Add(module);
        var access = new AxiCoreProductAccess
        {
            UserId = userId, ProductCode = AxiCoreProductCodes.AxiPlus, Status = AxiCoreProductAccessStatuses.Active
        };
        core.UserProductAccess.Add(access);
        await db.SaveChangesAsync();
        await core.SaveChangesAsync();
        var guard = new StudentContentAccess(db, core);
        var user = Principal(userId, "Student");
        Assert.True(await guard.CanAccessModuleAsync(user, userId, 7));
        Assert.False(await guard.CanAccessModuleAsync(user, userId, 8));
        module.IsUnlocked = false;
        await db.SaveChangesAsync();
        Assert.False(await guard.CanAccessModuleAsync(user, userId, 7));
        module.IsUnlocked = true;
        billing.GraceEndsAt = DateTime.UtcNow.AddDays(-1);
        await db.SaveChangesAsync();
        Assert.False(await guard.CanAccessModuleAsync(user, userId, 7));
        billing.GraceEndsAt = DateTime.UtcNow.AddDays(1);
        await db.SaveChangesAsync();
        access.Status = AxiCoreProductAccessStatuses.Inactive;
        await core.SaveChangesAsync();
        Assert.False(await guard.CanAccessModuleAsync(user, userId, 7));
    }

    [Fact]
    public async Task Mentor_must_be_assigned_to_the_students_batch()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await using var core = new AxiCoreDbContext(new DbContextOptionsBuilder<AxiCoreDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var mentor = Guid.NewGuid();
        var assistant = Guid.NewGuid();
        var student = new Student { Id = Guid.NewGuid(), UserId = Guid.NewGuid(),
            Batch = new Batch { Id = Guid.NewGuid(), MentorId = mentor, AssistantMentorId = assistant } };
        db.Students.Add(student);
        await db.SaveChangesAsync();
        var guard = new StudentContentAccess(db, core);
        Assert.True(await guard.CanActOnStudentAsync(Principal(mentor, "MainMentor"), student.UserId));
        Assert.True(await guard.CanActOnStudentAsync(Principal(assistant, "AssistantMentor"), student.UserId));
        Assert.False(await guard.CanActOnStudentAsync(Principal(Guid.NewGuid(), "MainMentor"), student.UserId));
        Assert.False(await guard.CanActOnStudentAsync(Principal(Guid.NewGuid(), "Student"), student.UserId));
    }

    private static ClaimsPrincipal Principal(Guid id, string role) => new(new ClaimsIdentity(
        new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, role) }, "test"));
}