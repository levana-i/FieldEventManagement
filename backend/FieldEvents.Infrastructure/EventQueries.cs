using FieldEvents.Application.Events;
using FieldEvents.Domain;
using Microsoft.EntityFrameworkCore;

namespace FieldEvents.Infrastructure;

public class EventQueries(FieldEventsDbContext db) : IEventQueries
{
    public Task<List<EventSummaryDto>> GetActiveAsync(CancellationToken cancellationToken) =>
        Summaries(db.Events.Where(IsActive)).ToListAsync(cancellationToken);

    public Task<List<EventSummaryDto>> GetAssignedToAsync(Guid technicianId, CancellationToken cancellationToken) =>
        Summaries(db.Events.Where(IsActive).Where(e => e.AssignedTechnicianId == technicianId))
            .ToListAsync(cancellationToken);

    public Task<EventDetailDto?> GetDetailAsync(Guid id, Guid userId, UserRole role, CancellationToken cancellationToken)
    {
        var query = db.Events.AsNoTracking().Where(e => e.Id == id);
        if (role == UserRole.Technician)
            query = query.Where(e => e.AssignedTechnicianId == userId);

        return query.Select(e => new EventDetailDto(
                e.Id, e.Title, e.Description, e.Source, e.ExternalId, e.Location, e.Priority, e.Status,
                e.AssignedTechnicianId, db.Users.Where(u => u.Id == e.AssignedTechnicianId).Select(u => u.DisplayName).FirstOrDefault(), e.CreatedAt, EF.Property<byte[]>(e, "RowVersion"),
                e.StatusHistory.OrderBy(h => h.Timestamp)
                    .Select(h => new StatusChangeDto(h.PreviousStatus, h.NewStatus, h.Timestamp, h.ChangedByUserId,
                        db.Users.Where(u => u.Id == h.ChangedByUserId).Select(u => u.DisplayName).FirstOrDefault()))
                    .ToList(),
                e.ReassignmentHistory.OrderBy(r => r.Timestamp)
                    .Select(r => new ReassignmentDto(
                        r.PreviousTechnicianId, db.Users.Where(u => u.Id == r.PreviousTechnicianId).Select(u => u.DisplayName).FirstOrDefault(),
                        r.NewTechnicianId, db.Users.Where(u => u.Id == r.NewTechnicianId).Select(u => u.DisplayName).FirstOrDefault(),
                        r.Timestamp, r.ChangedByUserId, db.Users.Where(u => u.Id == r.ChangedByUserId).Select(u => u.DisplayName).FirstOrDefault()))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Event, bool>> IsActive =
        e => e.Status != EventStatus.Closed && e.Status != EventStatus.Cancelled;

    public Task<List<TechnicianDto>> GetTechniciansAsync(CancellationToken cancellationToken) =>
        db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Technician)
            .OrderBy(u => u.DisplayName)
            .Select(u => new TechnicianDto(u.Id, u.DisplayName))
            .ToListAsync(cancellationToken);

    private IQueryable<EventSummaryDto> Summaries(IQueryable<Event> events) =>
        events.AsNoTracking()
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new EventSummaryDto(
                e.Id, e.Title, e.Source, e.Location, e.Priority, e.Status,
                e.AssignedTechnicianId, db.Users.Where(u => u.Id == e.AssignedTechnicianId).Select(u => u.DisplayName).FirstOrDefault(), e.CreatedAt, EF.Property<byte[]>(e, "RowVersion")));
}
