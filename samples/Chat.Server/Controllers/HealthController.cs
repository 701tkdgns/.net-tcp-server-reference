using Microsoft.AspNetCore.Mvc;

namespace Chat.Server.Controllers;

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
