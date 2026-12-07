using FieldEvents.Api.Contracts;
using FieldEvents.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

/// <summary>
/// STUBS ONLY. Every action returns 501 Not Implemented; nothing is persisted or sent.
/// Roles are enforced already so the final contract is visible to the Angular client.
/// When implemented, use the Domain operations (Event.Assign, Event.Reassign, Event.ChangeStatus),
/// compare the supplied RowVersion with the stored one and return 409 on a mismatch, and
/// return 404 for a technician on events not assigned to them.
/// </summary>
[ApiController]
[Authorize]
public class NotImplementedController : ControllerBase
{
    private ObjectResult NotYet(string what) =>
        StatusCode(StatusCodes.Status501NotImplemented,
            new ProblemDetails { Status = 501, Title = "Not implemented", Detail = what });

    // Dispatcher only. Uses Event.Reassign. (Assign is implemented in EventsController.)
    [HttpPost("api/events/{id:guid}/reassign")]
    [Authorize(Roles = nameof(UserRole.Dispatcher))]
    public IActionResult Reassign(Guid id, AssignEventRequest request) => NotYet("Reassign event");

    // Dispatcher, or the assigned technician. Uses Event.ChangeStatus.
    [HttpPost("api/events/{id:guid}/status")]
    public IActionResult ChangeStatus(Guid id, ChangeStatusRequest request) => NotYet("Update event status");

    // Dispatcher only. Needs a new Domain operation (Priority has a private setter).
    [HttpPost("api/events/{id:guid}/priority")]
    [Authorize(Roles = nameof(UserRole.Dispatcher))]
    public IActionResult ChangePriority(Guid id, ChangePriorityRequest request) => NotYet("Update event priority");

    // Dispatcher (any active event) or technician (treatment states only). Uses Event.ChangeStatus(Closed / Cancelled).
    [HttpPost("api/events/{id:guid}/close")]
    public IActionResult Close(Guid id, RowVersionRequest request) => NotYet("Close event");

    [HttpPost("api/events/{id:guid}/cancel")]
    public IActionResult Cancel(Guid id, RowVersionRequest request) => NotYet("Cancel event");

    // Technician only: asks the dispatchers to assign an available (New) event to them.
    [HttpPost("api/events/{id:guid}/assignment-requests")]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public IActionResult RequestAssignment(Guid id) => NotYet("Request assignment");

    // Assigned technician only. Needs a new Domain concept (comment).
    [HttpPost("api/events/{id:guid}/comments")]
    [Authorize(Roles = nameof(UserRole.Technician))]
    public IActionResult AddComment(Guid id, AddCommentRequest request) => NotYet("Add comment");

    // Dispatcher only: technician presence (see SignalR technicianPresenceChanged) and their assignments.
    [HttpGet("api/dashboard")]
    [Authorize(Roles = nameof(UserRole.Dispatcher))]
    public IActionResult Dashboard() => NotYet("Dispatcher dashboard");

    // Web Push subscription management (design only; delivery is not implemented).
    [HttpPost("api/push-subscriptions")]
    public IActionResult Subscribe(PushSubscriptionRequest request) => NotYet("Create push subscription");

    [HttpDelete("api/push-subscriptions")]
    public IActionResult Unsubscribe([FromQuery] string endpoint) => NotYet("Delete push subscription");
}
