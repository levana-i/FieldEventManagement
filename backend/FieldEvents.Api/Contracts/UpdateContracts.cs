using System.ComponentModel.DataAnnotations;
using FieldEvents.Domain;

namespace FieldEvents.Api.Contracts;

// Request contracts for endpoints that are not implemented yet (see NotImplementedController).
// RowVersion is the base64 value returned by the read endpoints; updates must reject a stale one with 409.

public sealed class AssignEventRequest
{
    [Required] public Guid? TechnicianId { get; init; }
    [Required] public byte[]? RowVersion { get; init; }
}

public sealed class ChangeStatusRequest
{
    [Required] public EventStatus? Status { get; init; }
    [Required] public byte[]? RowVersion { get; init; }
}

public sealed class ChangePriorityRequest
{
    [Required] public EventPriority? Priority { get; init; }
    [Required] public byte[]? RowVersion { get; init; }
}

public sealed class RowVersionRequest
{
    [Required] public byte[]? RowVersion { get; init; }
}

public sealed class AddCommentRequest
{
    [Required, MaxLength(2000)] public string? Text { get; init; }
}

public sealed class PushSubscriptionRequest
{
    [Required, MaxLength(2000)] public string? Endpoint { get; init; }
    [Required, MaxLength(200)] public string? P256dh { get; init; }
    [Required, MaxLength(200)] public string? Auth { get; init; }
}
