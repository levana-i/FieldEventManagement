using FieldEvents.Application.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace FieldEvents.Api.Hubs;

public class SignalREventNotifier(IHubContext<NotificationsHub> hub, ILogger<SignalREventNotifier> logger) : IEventNotifier
{
    public async Task EventCreatedAsync(EventCreatedNotification notification)
    {
        try
        {
            await hub.Clients.Group(NotificationsHub.DispatchersGroup).SendAsync("eventCreated", new
            {
                id = notification.Id,
                title = notification.Title,
                source = notification.Source,
                priority = notification.Priority,
                receivedAt = notification.ReceivedAt
            });
        }
        catch (Exception ex)
        {
            // The event is already persisted; a failed notification must not fail the ingestion request.
            logger.LogError(ex, "Failed to send eventCreated notification for event {EventId}.", notification.Id);
        }
    }

    public async Task EventAssignedAsync(EventAssignedNotification notification)
    {
        try
        {
            // The default IUserIdProvider identifies users by their NameIdentifier claim.
            await hub.Clients.User(notification.TechnicianId.ToString()).SendAsync("eventAssigned", new
            {
                id = notification.Id,
                title = notification.Title
            });
        }
        catch (Exception ex)
        {
            // The assignment is already saved; a failed notification must not fail the request.
            logger.LogError(ex, "Failed to send eventAssigned notification for event {EventId}.", notification.Id);
        }
    }
}
