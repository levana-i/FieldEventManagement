using System.Security.Claims;
using FieldEvents.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FieldEvents.Api.Hubs;

/// <summary>
/// Server-to-client messages only (no client-callable methods).
/// "eventCreated" { id, title, source, priority, receivedAt } and
/// "technicianPresenceChanged" { userId, online } are sent to the "dispatchers" group;
/// "eventAssigned" { id, title } is sent to the assigned technician only.
/// </summary>
[Authorize]
public class NotificationsHub(PresenceTracker presence) : Hub
{
    public const string DispatchersGroup = "dispatchers";

    public override async Task OnConnectedAsync()
    {
        var userId = CurrentUserId;

        if (Context.User!.IsInRole(nameof(UserRole.Dispatcher)))
            await Groups.AddToGroupAsync(Context.ConnectionId, DispatchersGroup);

        if (presence.Connected(userId, Context.ConnectionId) && IsTechnician)
            await NotifyPresenceAsync(userId, online: true);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = CurrentUserId;

        if (presence.Disconnected(userId, Context.ConnectionId) && IsTechnician)
            await NotifyPresenceAsync(userId, online: false);

        await base.OnDisconnectedAsync(exception);
    }

    private Guid CurrentUserId => Guid.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private bool IsTechnician => Context.User!.IsInRole(nameof(UserRole.Technician));

    private Task NotifyPresenceAsync(Guid userId, bool online) =>
        Clients.Group(DispatchersGroup).SendAsync("technicianPresenceChanged", new { userId, online });
}
