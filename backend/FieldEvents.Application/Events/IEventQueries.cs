using FieldEvents.Domain;

namespace FieldEvents.Application.Events;

public interface IEventQueries
{
    Task<List<EventSummaryDto>> GetActiveAsync(CancellationToken cancellationToken);

    Task<List<EventSummaryDto>> GetAssignedToAsync(Guid technicianId, CancellationToken cancellationToken);

    /// <summary>
    /// Returns null if the event does not exist or the caller may not see it: a technician only sees
    /// events assigned to them, so the caller cannot tell the two cases apart.
    /// </summary>
    Task<EventDetailDto?> GetDetailAsync(Guid id, Guid userId, UserRole role, CancellationToken cancellationToken);

    Task<List<TechnicianDto>> GetTechniciansAsync(CancellationToken cancellationToken);
}
