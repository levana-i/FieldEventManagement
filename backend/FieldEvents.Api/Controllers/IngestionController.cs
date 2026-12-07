using FieldEvents.Api.Authentication;
using FieldEvents.Application.Ingestion;
using Microsoft.AspNetCore.Mvc;

namespace FieldEvents.Api.Controllers;

[ApiController]
[Route("api/ingestion")]
[AgentKey]
public class IngestionController(EventIngestionService ingestionService) : ControllerBase
{
    [HttpPost("events")]
    public async Task<IActionResult> IngestEvent(IngestEventRequest request, CancellationToken cancellationToken)
    {
        var result = await ingestionService.IngestAsync(request, cancellationToken);

        return result.Duplicate
            ? Ok(new { id = result.Id, duplicate = true })
            : StatusCode(StatusCodes.Status201Created, new { id = result.Id });
    }
}
