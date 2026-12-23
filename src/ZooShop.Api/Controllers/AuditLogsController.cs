using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using Microsoft.AspNetCore.Authorization;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Администратор")]
public class AuditLogsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? tableName, [FromQuery] string? actionType, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(tableName))
            query = query.Where(a => a.TableName == tableName);
        if (!string.IsNullOrWhiteSpace(actionType))
            query = query.Where(a => a.ActionType == actionType);

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.LogId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new AuditLogResponse(a.LogId, a.TableName, a.ActionType, a.RecordId, a.ActionTime, a.Details))
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }
}
