using FieldEvents.Application.Ingestion;
using FieldEvents.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure;

public class EventIngestionStore(FieldEventsDbContext db) : IEventIngestionStore
{
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<Guid?> FindIdAsync(string source, string externalId, CancellationToken cancellationToken)
    {
        var id = await db.Events
            .AsNoTracking()
            .Where(e => e.Source == source && e.ExternalId == externalId)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return id;
    }

    public async Task<bool> TryAddAsync(Event @event, CancellationToken cancellationToken)
    {
        db.Events.Add(@event);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // Drop the failed entity so the context can be used to load the existing event.
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
