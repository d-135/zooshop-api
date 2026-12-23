using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Администратор")]
public class EmployeesController(AppDbContext db, IPasswordHasher<Employee> hasher) : ControllerBase
{
    private static readonly string[] AllowedRoles = ["Администратор", "Продавец", "Кладовщик"];

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? roleName, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.Employees.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(roleName))
            query = query.Where(e => e.RoleName == roleName);

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderBy(e => e.EmployeeId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new EmployeeResponse(e.EmployeeId, e.Login, e.FullName, e.RoleName))
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeResponse>> GetById(int id, CancellationToken ct)
    {
        var e = await db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.EmployeeId == id, ct);
        return e is null ? NotFound() : Ok(new EmployeeResponse(e.EmployeeId, e.Login, e.FullName, e.RoleName));
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> Create([FromBody] CreateEmployeeRequest req, CancellationToken ct)
    {
        if (!AllowedRoles.Contains(req.RoleName))
            return BadRequest(new { message = "Допустимые роли: Администратор, Продавец, Кладовщик" });

        if (await db.Employees.AnyAsync(e => e.Login == req.Login, ct))
            return Conflict(new { message = "Пользователь с таким логином уже существует" });

        var entity = new Employee
        {
            EmployeeId = await db.GetNextIdAsync("employees", ct),
            Login = req.Login.Trim(),
            FullName = req.FullName.Trim(),
            RoleName = req.RoleName,
            IsActive = true
        };
        entity.Password = hasher.HashPassword(entity, req.Password);

        db.Employees.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = new EmployeeResponse(entity.EmployeeId, entity.Login, entity.FullName, entity.RoleName);
        return CreatedAtAction(nameof(GetById), new { id = entity.EmployeeId }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeResponse>> Update(int id, [FromBody] UpdateEmployeeRequest req, CancellationToken ct)
    {
        if (!AllowedRoles.Contains(req.RoleName))
            return BadRequest(new { message = "Допустимые роли: Администратор, Продавец, Кладовщик" });

        var entity = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == id, ct);
        if (entity is null) return NotFound();

        if (await db.Employees.AnyAsync(e => e.Login == req.Login && e.EmployeeId != id, ct))
            return Conflict(new { message = "Пользователь с таким логином уже существует" });

        entity.Login = req.Login.Trim();
        entity.FullName = req.FullName.Trim();
        entity.RoleName = req.RoleName;
        if (!string.IsNullOrWhiteSpace(req.Password))
            entity.Password = hasher.HashPassword(entity, req.Password);

        await db.SaveChangesAsync(ct);
        return Ok(new EmployeeResponse(entity.EmployeeId, entity.Login, entity.FullName, entity.RoleName));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entity = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == id, ct);
        if (entity is null) return NotFound();

        if (await db.Receipts.AnyAsync(r => r.EmployeeId == id, ct) || await db.OrderRequests.AnyAsync(o => o.EmployeeId == id, ct))
            return Conflict(new { message = "Нельзя удалить сотрудника, связанного с чеками или заявками" });

        db.Employees.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
