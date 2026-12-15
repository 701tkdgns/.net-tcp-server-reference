using Chat.Server.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace Chat.Server.Controllers;

[ApiController]
[Route("rooms")]
public class RoomsController : ControllerBase
{
    private readonly IRoomStats roomStats;

    public RoomsController(IRoomStats roomStats)
    {
        this.roomStats = roomStats;
    }

    [HttpGet("stats")]
    public IActionResult Getstats()
    {
        return Ok(roomStats.Snapshot());
    }
}
