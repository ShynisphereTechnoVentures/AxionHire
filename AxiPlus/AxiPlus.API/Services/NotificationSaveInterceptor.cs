using AxiPlus.Domain.Entities;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AxiPlus.API.Services;

// The database remains the source of truth; reconnecting clients reload their unread count.
public sealed class NotificationSaveInterceptor(IHubContext<NotificationHub> hub, ILogger<NotificationSaveInterceptor> logger) : SaveChangesInterceptor
{
    private Guid[] studentIds = [];
    private bool administrators;
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
    {
        studentIds = data.Context!.ChangeTracker.Entries<StudentNotification>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => x.Entity.StudentId).Distinct().ToArray();
        administrators = data.Context.ChangeTracker.Entries<AdminNotification>()
            .Any(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
        return ValueTask.FromResult(result);
    }

    public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data, int result, CancellationToken ct = default)
    {
        try
        {
            if (data.Context is AppDbContext db && studentIds.Length > 0)
            {
                var users = await db.Students.Where(x => studentIds.Contains(x.Id)).Select(x => x.UserId).ToListAsync(ct);
                foreach (var id in users)
                    await hub.Clients.Group("student:" + id).SendAsync("NotificationsChanged", ct);
            }
            if (administrators) await hub.Clients.Group("administrators").SendAsync("NotificationsChanged", ct);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Notification delivery failed after database commit."); }
        finally { studentIds = []; administrators = false; }
        return result;
    }
}
