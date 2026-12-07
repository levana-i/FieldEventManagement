using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Agent.Reception;

/// <summary>Event contract accepted by the Agent. Source is taken from X-Source-Id, not from the body.</summary>
public sealed class EventRequest
{
    [Required, MaxLength(200)]
    public string? ExternalId { get; init; }

    [Required, MaxLength(200)]
    public string? Title { get; init; }

    [MaxLength(4000)]
    public string? Description { get; init; }

    [MaxLength(500)]
    public string? Location { get; init; }

    [Required]
    public DateTimeOffset? OccurredAt { get; init; }
}
