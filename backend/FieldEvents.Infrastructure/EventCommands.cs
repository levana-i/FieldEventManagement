using FieldEvents.Application.Events;
using FieldEvents.Application.Notifications;
using FieldEvents.Domain;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure;

public class EventCommands(FieldEventsDbContext db, IEventNotifier notifier) : IEventCommands
{
    public async Task<AssignResult> AssignAsync(
        Guid eventId, Guid technicianId, byte[] rowVersion, Guid dispatcherId, CancellationToken cancellationToken)
    {
        var @event = await db.Events.FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (@event is null)
            return AssignResult.NotFound;

        var rowVersionProperty = db.Entry(@event).Property<byte[]>("RowVersion");
        if (!rowVersionProperty.CurrentValue!.SequenceEqual(rowVersion))
            return AssignResult.Conflict;

        if (!await db.Users.AnyAsync(u => u.Id == technicianId && u.Role == UserRole.Technician, cancellationToken))
            return AssignResult.UnknownTechnician;

        try
        {
            @event.Assign(technicianId, dispatcherId, UserRole.Dispatcher, DateTime.UtcNow);
        }
        catch (InvalidOperationException)
        {
            return AssignResult.InvalidTransition;
        }

        // The save is rejected if the row changed after it was read above.
        rowVersionProperty.OriginalValue = rowVersion;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AssignResult.Conflict;
        }

        await notifier.EventAssignedAsync(new EventAssignedNotification(@event.Id, @event.Title, technicianId));
        return AssignResult.Assigned;
    }
}
