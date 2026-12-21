using Microsoft.AspNetCore.Mvc;
using Nereyiz.Api.Models;

namespace Nereyiz.Api.Controllers;

[ApiController]
[Route("health")]
[Tags("Sağlık")]
[Produces("application/json")]
public class HealthController : ControllerBase
{
    [HttpGet(Name = "GetHealthStatus")]
    [EndpointSummary("API ayakta mı?")]
    [EndpointDescription("Barındırma servisi ve uyanık tutma görevi bu adresi kontrol eder.")]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    public IActionResult GetHealthStatus()
    {
        return Ok(new HealthResponse("ok", DateTime.UtcNow));
    }
}
