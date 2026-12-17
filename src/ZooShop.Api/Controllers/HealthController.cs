using Microsoft.AspNetCore.Mvc;
using ZooShop.Api.Data;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Check(CancellationToken ct) =>
        await db.Database.CanConnectAsync(ct)
            ? Ok(new { status = "ok" })
            : StatusCode(503, new { status = "db_unavailable" });
}
