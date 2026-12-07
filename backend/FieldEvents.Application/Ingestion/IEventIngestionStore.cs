using FieldEvents.Domain;

namespace FieldEvents.Application.Ingestion;

public interface IEventIngestionStore
{
    Task<Guid?> FindIdAsync(string source, string externalId, CancellationToken cancellationToken);

    /// <summary>Persists the event. Returns false if an event with the same Source and ExternalId already exists.</summary>
    Task<bool> TryAddAsync(Event @event, CancellationToken cancellationToken);
}
