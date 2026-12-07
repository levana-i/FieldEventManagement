using FieldEvents.Domain;

namespace FieldEvents.Application.Notifications;

/// <summary>ReceivedAt is the server's reception time (UTC), not the time the event occurred.</summary>
public sealed record EventCreatedNotification(Guid Id, string Title, string Source, EventPriority Priority, DateTime ReceivedAt);

/// <summary>Sent only to the assigned technician.</summary>
public sealed record EventAssignedNotification(Guid Id, string Title, Guid TechnicianId);

public interface IEventNotifier
{
    /// <summary>Must not throw: a notification failure may not fail an already persisted request.</summary>
    Task EventCreatedAsync(EventCreatedNotification notification);

    /// <summary>Must not throw: the assignment is already saved.</summary>
    Task EventAssignedAsync(EventAssignedNotification notification);
}
