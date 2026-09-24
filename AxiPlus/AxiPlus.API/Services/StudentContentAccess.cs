using System.Security.Claims;
using AxiCore.Identity;
using AxiCore.Persistence;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

public sealed class StudentContentAccess(AppDbContext context, AxiCoreDbContext core)
{
    public async Task<bool> CanActOnStudentAsync(ClaimsPrincipal user, Guid studentUserId)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return false;
        if (user.IsInRole("Admin") || user.IsInRole("SuperAdmin")) return true;
        if (user.IsInRole("Student") && actorId == studentUserId) return true;
        if (!user.IsInRole("MainMentor") && !user.IsInRole("AssistantMentor")) return false;
        return await context.Students.AnyAsync(x => x.UserId == studentUserId && x.Batch != null &&
            (x.Batch.MentorId == actorId || x.Batch.AssistantMentorId == actorId));
    }

    public async Task<bool> CanAccessModuleAsync(ClaimsPrincipal user, Guid studentUserId, int moduleId)
    {
        if (!await CanActOnStudentAsync(user, studentUserId)) return false;
        if (!user.IsInRole("Student")) return true;
        var now = DateTime.UtcNow;
        return await core.UserProductAccess.AnyAsync(x => x.UserId == studentUserId &&
                x.ProductCode == AxiCoreProductCodes.AxiPlus && (x.ExpiresAt == null || x.ExpiresAt > now) &&
                (x.Status == AxiCoreProductAccessStatuses.Active || x.Status == AxiCoreProductAccessStatuses.Trial)) &&
            await context.StudentModules.AnyAsync(x => x.Student.UserId == studentUserId &&
                x.ModuleId == moduleId && x.IsUnlocked && x.Status != ModuleStatus.Locked &&
                x.Student.BillingAccount != null && x.Student.BillingAccount.Status != BillingStatus.Locked &&
                x.Student.BillingAccount.GraceEndsAt >= now);
    }

    public async Task<bool> CanAccessLessonAsync(ClaimsPrincipal user, Guid studentUserId, Guid lessonId)
    {
        var moduleId = await context.Lessons.Where(x => x.Id == lessonId && x.IsPublished)
            .Select(x => (int?)x.ModuleId).FirstOrDefaultAsync();
        return moduleId.HasValue && await CanAccessModuleAsync(user, studentUserId, moduleId.Value);
    }
}