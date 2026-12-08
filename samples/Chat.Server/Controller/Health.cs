using Microsoft.AspNetCore.Mvc;

namespace Server.Controller;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "up" });
    }
}
