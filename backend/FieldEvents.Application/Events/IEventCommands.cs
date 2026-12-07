namespace FieldEvents.Application.Events;

public enum AssignResult { Assigned, NotFound, UnknownTechnician, InvalidTransition, Conflict }

public interface IEventCommands
{
    Task<AssignResult> AssignAsync(
        Guid eventId, Guid technicianId, byte[] rowVersion, Guid dispatcherId, CancellationToken cancellationToken);
}
