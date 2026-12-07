using FieldEvents.Domain;
using FieldEvents.Application.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route("api/technicians")]
[Authorize(Roles = nameof(UserRole.Dispatcher))]
public class TechniciansController(IEventQueries queries) : ControllerBase
{
    /// <summary>Dispatcher only: all technicians as { id, displayName }.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken) =>
        Ok(await queries.GetTechniciansAsync(cancellationToken));
}
