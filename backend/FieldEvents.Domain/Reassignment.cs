namespace FieldEvents.Domain;

public sealed record Reassignment(
    Guid PreviousTechnicianId,
    Guid NewTechnicianId,
    DateTime Timestamp,
    Guid ChangedByUserId);
