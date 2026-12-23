using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/order-requests")]
[Authorize]
public class OrderRequestsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.OrderRequests.Include(o => o.Product).Include(o => o.Employee).AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(o => o.OrderId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderRequestResponse(o.OrderId, o.ProductId, o.Product!.Name, o.EmployeeId, o.Employee!.FullName, o.RequestedQuantity, o.CreatedAt, o.Status))
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderRequestResponse>> GetById(int id, CancellationToken ct)
    {
        var o = await db.OrderRequests.Include(x => x.Product).Include(x => x.Employee).AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == id, ct);
        return o is null
            ? NotFound()
            : Ok(new OrderRequestResponse(o.OrderId, o.ProductId, o.Product!.Name, o.EmployeeId, o.Employee!.FullName, o.RequestedQuantity, o.CreatedAt, o.Status));
    }

    [HttpPost]
    public async Task<ActionResult<OrderRequestResponse>> Create([FromBody] CreateOrderRequest req, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.ProductId == req.ProductId, ct);
        if (product is null) return NotFound(new { message = "Товар не найден" });

        var idClaim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var empId)) return Unauthorized();

        var employee = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == empId, ct);
        if (employee is null) return NotFound(new { message = "Сотрудник не найден" });

        var entity = new OrderRequest
        {
            OrderId = await db.GetNextIdAsync("order_request", ct),
            ProductId = req.ProductId,
            EmployeeId = empId,
            RequestedQuantity = req.RequestedQuantity,
            CreatedAt = DateTime.Now,
            Status = "Ожидание поставки"
        };

        db.OrderRequests.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = new OrderRequestResponse(entity.OrderId, entity.ProductId, product.Name, entity.EmployeeId, employee.FullName, entity.RequestedQuantity, entity.CreatedAt, entity.Status);
        return CreatedAtAction(nameof(GetById), new { id = entity.OrderId }, dto);
    }

     [HttpPost("{id:int}/receive")]
    [Authorize(Roles = "Администратор,Кладовщик")]
    public async Task<ActionResult<OrderRequestResponse>> Receive(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var order = await db.OrderRequests
            .Include(o => o.Product)
            .Include(o => o.Employee)
            .FirstOrDefaultAsync(o => o.OrderId == id, ct);

        if (order is null) return NotFound();

        if (order.Status != "Ожидание поставки")
            return Conflict(new { message = $"Нельзя принять заявку в статусе '{order.Status}'" });

        order.Status = "Поступил на склад";
        order.Product!.StockQuantity += order.RequestedQuantity;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new OrderRequestResponse(
            order.OrderId, order.ProductId, order.Product.Name,
            order.EmployeeId, order.Employee!.FullName,
            order.RequestedQuantity, order.CreatedAt, order.Status));
    }


    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "Администратор,Кладовщик")]
    public async Task<ActionResult<OrderRequestResponse>> Cancel(int id, CancellationToken ct)
    {
        var order = await db.OrderRequests.Include(o => o.Product).Include(o => o.Employee).FirstOrDefaultAsync(o => o.OrderId == id, ct);
        if (order is null) return NotFound();

        if (order.Status != "Ожидание поставки")
            return Conflict(new { message = $"Нельзя отменить заявку в статусе '{order.Status}'" });

        order.Status = "Отменена";
        await db.SaveChangesAsync(ct);

        return Ok(new OrderRequestResponse(order.OrderId, order.ProductId, order.Product!.Name, order.EmployeeId, order.Employee!.FullName, order.RequestedQuantity, order.CreatedAt, order.Status));
    }
}
