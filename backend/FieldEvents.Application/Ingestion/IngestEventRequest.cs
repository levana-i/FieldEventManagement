using System.ComponentModel.DataAnnotations;

namespace FieldEvents.Application.Ingestion;

public sealed class IngestEventRequest
{
    [Required, MaxLength(100)]
    public string? Source { get; init; }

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
