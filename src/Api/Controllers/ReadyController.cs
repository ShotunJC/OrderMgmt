using Api.Data;
using Api.Messaging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
public class ReadyController : ControllerBase
{
    [HttpGet("/ready")]
    public async Task<IActionResult> Ready(
        [FromServices] AppDbContext db,
        [FromServices] IRabbitHealth rabbit,
        CancellationToken ct)
    {
        var dbOk = await db.Database.CanConnectAsync(ct);
        var rabbitOk = await rabbit.CanConnectAsync(ct);

        if (dbOk && rabbitOk)
            return Ok(new { status = "ready", db = "ok", rabbit = "ok" });

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            status = "not-ready",
            db = dbOk ? "ok" : "down",
            rabbit = rabbitOk ? "ok" : "down"
        });
    }
}
