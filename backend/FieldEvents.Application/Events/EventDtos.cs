using FieldEvents.Domain;

namespace FieldEvents.Application.Events;

/// <summary>RowVersion is serialized as base64; clients send it back unchanged when updating an event.</summary>
public sealed record EventSummaryDto(
    Guid Id,
    string Title,
    string Source,
    string Location,
    EventPriority Priority,
    EventStatus Status,
    Guid? AssignedTechnicianId,
    string? AssignedTechnicianName,
    DateTime CreatedAt,
    byte[] RowVersion);

public sealed record EventDetailDto(
    Guid Id,
    string Title,
    string Description,
    string Source,
    string ExternalId,
    string Location,
    EventPriority Priority,
    EventStatus Status,
    Guid? AssignedTechnicianId,
    string? AssignedTechnicianName,
    DateTime CreatedAt,
    byte[] RowVersion,
    IReadOnlyList<StatusChangeDto> StatusHistory,
    IReadOnlyList<ReassignmentDto> ReassignmentHistory);

public sealed record StatusChangeDto(
    EventStatus PreviousStatus, EventStatus NewStatus, DateTime Timestamp, Guid ChangedByUserId, string? ChangedByName);

public sealed record ReassignmentDto(
    Guid PreviousTechnicianId, string? PreviousTechnicianName,
    Guid NewTechnicianId, string? NewTechnicianName,
    DateTime Timestamp, Guid ChangedByUserId, string? ChangedByName);

public sealed record TechnicianDto(Guid Id, string DisplayName);
