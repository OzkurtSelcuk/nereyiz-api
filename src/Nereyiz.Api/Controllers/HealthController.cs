using Microsoft.AspNetCore.Mvc;

namespace Nereyiz.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet(Name = "GetHealthStatus")]
    public IActionResult GetHealthStatus()
    {
        return Ok(new { status = "ok", time = DateTime.UtcNow });
    }
}
