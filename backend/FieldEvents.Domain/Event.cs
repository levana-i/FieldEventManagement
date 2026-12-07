namespace FieldEvents.Domain;

public class Event
{
    private readonly List<StatusChange> _statusHistory = [];
    private readonly List<Reassignment> _reassignmentHistory = [];

    public Guid Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public string Source { get; private set; }
    public string ExternalId { get; private set; }
    public string Location { get; private set; }
    public EventPriority Priority { get; private set; }
    public EventStatus Status { get; private set; }
    public Guid? AssignedTechnicianId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyList<StatusChange> StatusHistory => _statusHistory;
    public IReadOnlyList<Reassignment> ReassignmentHistory => _reassignmentHistory;

    public Event(string title, string description, string source, string externalId, string location,
        EventPriority priority, DateTime createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);

        Id = Guid.NewGuid();
        Title = title;
        Description = description ?? string.Empty;
        Source = source;
        ExternalId = externalId;
        Location = location ?? string.Empty;
        Priority = priority;
        Status = EventStatus.New;
        CreatedAt = createdAt;
    }

    public void Assign(Guid technicianId, Guid userId, UserRole role, DateTime timestamp)
    {
        EnsureDispatcher(role, "assign");

        if (technicianId == Guid.Empty)
            throw new ArgumentException("Technician id is required.", nameof(technicianId));

        Transition(EventStatus.Assigned, userId, role, timestamp);
        AssignedTechnicianId = technicianId;
    }

    public void Reassign(Guid newTechnicianId, Guid userId, UserRole role, DateTime timestamp)
    {
        EnsureDispatcher(role, "reassign");

        if (Status != EventStatus.Assigned || AssignedTechnicianId is not { } previousTechnicianId)
            throw new InvalidOperationException("Only an event in status Assigned can be reassigned.");

        if (newTechnicianId == Guid.Empty)
            throw new ArgumentException("Technician id is required.", nameof(newTechnicianId));

        if (newTechnicianId == previousTechnicianId)
            throw new InvalidOperationException("The event is already assigned to this technician.");

        _reassignmentHistory.Add(new Reassignment(previousTechnicianId, newTechnicianId, timestamp, userId));
        AssignedTechnicianId = newTechnicianId;
    }

    public void ChangeStatus(EventStatus newStatus, Guid userId, UserRole role, DateTime timestamp)
    {
        if (newStatus == EventStatus.Assigned)
            throw new InvalidOperationException("Use Assign to assign an event to a technician.");

        if (role == UserRole.Technician && AssignedTechnicianId != userId)
            throw new UnauthorizedAccessException("A technician can only change the status of events assigned to them.");

        Transition(newStatus, userId, role, timestamp);
    }

    private void Transition(EventStatus newStatus, Guid userId, UserRole role, DateTime timestamp)
    {
        EventStateMachine.EnsureAllowed(Status, newStatus, role);

        _statusHistory.Add(new StatusChange(Status, newStatus, timestamp, userId));
        Status = newStatus;
    }

    private static void EnsureDispatcher(UserRole role, string action)
    {
        if (role != UserRole.Dispatcher)
            throw new UnauthorizedAccessException($"Only a dispatcher can {action} an event.");
    }
}
