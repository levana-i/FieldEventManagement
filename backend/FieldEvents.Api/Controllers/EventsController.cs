using System.Security.Claims;
using FieldEvents.Api.Contracts;
using FieldEvents.Domain;
using FieldEvents.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

/// <summary>Working read endpoints. Update endpoints are stubs in <see cref="NotImplementedController"/>.</summary>
[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController(IEventQueries queries, IEventCommands commands) : ControllerBase
{
    /// <summary>Dispatcher: all active (not Closed/Cancelled) events, newest first.</summary>
    [HttpGet("active")]
    [Authorize(Roles = nameof(UserRole.Dispatcher))]
    public async Task<IActionResult> GetActive(CancellationToken cancellationToken) =>
        Ok(await queries.GetActiveAsync(cancellationToken));

    /// <summary>Technician: their own active assigned events.</summary>
    [HttpGet("assigned")]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public async Task<IActionResult> GetAssigned(CancellationToken cancellationToken) =>
        Ok(await queries.GetAssignedToAsync(CurrentUserId, cancellationToken));

    /// <summary>Event with status and reassignment history. A technician gets 404 for events not assigned to them.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken cancellationToken)
    {
        var role = User.IsInRole(nameof(UserRole.Dispatcher)) ? UserRole.Dispatcher : UserRole.Technician;
        var detail = await queries.GetDetailAsync(id, CurrentUserId, role, cancellationToken);
        return detail is null ? NotFound() : Ok(detail);
    }

    /// <summary>
    /// Dispatcher only. Assigns a New event to a technician (Event.Assign). 204 on success;
    /// 404 unknown event; 400 unknown technician or invalid transition; 409 if rowVersion is stale.
    /// </summary>
    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = nameof(UserRole.Dispatcher))]
    public async Task<IActionResult> Assign(Guid id, AssignEventRequest request, CancellationToken cancellationToken)
    {
        var result = await commands.AssignAsync(
            id, request.TechnicianId!.Value, request.RowVersion!, CurrentUserId, cancellationToken);

        return result switch
        {
            AssignResult.Assigned => NoContent(),
            AssignResult.NotFound => NotFound(),
            AssignResult.UnknownTechnician => Problem(detail: "Unknown technician.", statusCode: StatusCodes.Status400BadRequest),
            AssignResult.InvalidTransition => Problem(detail: "Only a New event can be assigned.", statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(detail: "The event was modified by someone else. Reload and try again.", statusCode: StatusCodes.Status409Conflict)
        };
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
