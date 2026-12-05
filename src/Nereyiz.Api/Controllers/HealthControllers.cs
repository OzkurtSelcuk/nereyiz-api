using Microsoft.AspNetCore.Mvc;

namespace Nereyiz.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    private static readonly string[] Summaries = new[]
    {
        "Healthy", "Sick", "Recovering", "Critical", "Stable"
    };

    [HttpGet(Name = "GetHealthStatus")]
    public IActionResult GetHealthStatus()
    {
        return Ok(new { status = "ok", time = DateTime.UtcNow });
    }
}
