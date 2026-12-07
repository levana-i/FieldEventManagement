using FieldEvents.Application.Notifications;
using FieldEvents.Domain;

namespace FieldEvents.Application.Ingestion;

public class EventIngestionService(IEventIngestionStore store, IEventNotifier notifier)
{
    // The ingestion request carries no priority, so new events start with a default one.
    private const EventPriority DefaultPriority = EventPriority.Medium;

    /// <summary>The request must already be validated.</summary>
    public async Task<IngestEventResult> IngestAsync(IngestEventRequest request, CancellationToken cancellationToken)
    {
        var receivedAt = DateTime.UtcNow;
        var source = request.Source!;
        var externalId = request.ExternalId!;

        var existingId = await store.FindIdAsync(source, externalId, cancellationToken);
        if (existingId is { } id)
            return new IngestEventResult(id, Duplicate: true);

        var @event = new Event(request.Title!, request.Description ?? string.Empty, source, externalId,
            request.Location ?? string.Empty, DefaultPriority, request.OccurredAt!.Value.UtcDateTime);

        if (await store.TryAddAsync(@event, cancellationToken))
        {
            // Only after the event is committed; duplicates never notify.
            await notifier.EventCreatedAsync(
                new EventCreatedNotification(@event.Id, @event.Title, @event.Source, @event.Priority, receivedAt));
            return new IngestEventResult(@event.Id, Duplicate: false);
        }

        // A concurrent request inserted the same Source/ExternalId first.
        existingId = await store.FindIdAsync(source, externalId, cancellationToken)
            ?? throw new InvalidOperationException("Duplicate event reported by the database but not found.");
        return new IngestEventResult(existingId.Value, Duplicate: true);
    }
}
