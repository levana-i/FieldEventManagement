namespace FieldEvents.Domain;

public static class EventStateMachine
{
    private static readonly Dictionary<EventStatus, EventStatus[]> Transitions = new()
    {
        [EventStatus.New] = [EventStatus.Assigned, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.Assigned] = [EventStatus.InProgress, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.InProgress] = [EventStatus.WaitingForInformation, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.WaitingForInformation] = [EventStatus.InProgress, EventStatus.Closed, EventStatus.Cancelled],
        [EventStatus.Closed] = [],
        [EventStatus.Cancelled] = []
    };

    /// <summary>States in which a technician is treating the event.</summary>
    public static bool IsTreatmentState(EventStatus status) =>
        status is EventStatus.InProgress or EventStatus.WaitingForInformation;

    public static bool IsActive(EventStatus status) =>
        status is not (EventStatus.Closed or EventStatus.Cancelled);

    public static bool IsTransitionAllowed(EventStatus from, EventStatus to) =>
        Transitions[from].Contains(to);

    /// <summary>
    /// Dispatcher may close or cancel any active event. A technician may close only from a treatment state
    /// and may never cancel. Other transitions are not role-restricted.
    /// </summary>
    public static bool IsRoleAllowed(EventStatus from, EventStatus to, UserRole role) =>
        role == UserRole.Dispatcher
        || to switch
        {
            EventStatus.Closed => IsTreatmentState(from),
            EventStatus.Cancelled => false,
            _ => true
        };

    /// <summary>Throws if the transition is not structurally valid or the role may not perform it.</summary>
    public static void EnsureAllowed(EventStatus from, EventStatus to, UserRole role)
    {
        if (!IsTransitionAllowed(from, to))
            throw new InvalidOperationException($"Transition from {from} to {to} is not allowed.");

        if (!IsRoleAllowed(from, to, role))
            throw new UnauthorizedAccessException($"A {role} cannot change an event from {from} to {to}.");
    }
}
