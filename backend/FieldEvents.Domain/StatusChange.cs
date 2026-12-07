namespace FieldEvents.Domain;

public sealed record StatusChange(
    EventStatus PreviousStatus,
    EventStatus NewStatus,
    DateTime Timestamp,
    Guid ChangedByUserId);
