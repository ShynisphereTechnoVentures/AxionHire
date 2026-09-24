using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AxiPlus.API.Services;

[Authorize(Roles = "Student,Admin,SuperAdmin")]
public sealed class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User!.IsInRole("Admin") || Context.User.IsInRole("SuperAdmin"))
            await Groups.AddToGroupAsync(Context.ConnectionId, "administrators");
        else if (Guid.TryParse(Context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, "student:" + userId);
        await base.OnConnectedAsync();
    }
}
