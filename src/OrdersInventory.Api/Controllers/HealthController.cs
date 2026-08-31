using Microsoft.AspNetCore.Mvc;
using OrdersInventory.Api.Data;

namespace OrdersInventory.Api.Controllers;

[ApiController]
[Route("/health/readiness")]
public class HealthController : ControllerBase
{
    private readonly OrdersDbContext _db;

    public HealthController(OrdersDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var canConnect = await _db.Database.CanConnectAsync();
        if (canConnect) return Ok(new { status = "healthy" });
        return StatusCode(503, new { status = "unhealthy" });
    }
}
