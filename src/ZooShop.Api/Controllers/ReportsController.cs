using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using Microsoft.AspNetCore.Authorization;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController(AppDbContext db) : ControllerBase
{
    // Отчёт 1: Средняя и максимальная цена по категориям (AVG, MAX, COUNT)
    [HttpGet("category-prices")]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<IEnumerable<CategoryPriceReportItem>>> GetCategoryPrices([FromQuery] decimal? minAvgPrice, CancellationToken ct = default)
    {
        var data = await db.Categories.AsNoTracking()
            .Where(c => c.Products.Any())
            .Select(c => new CategoryPriceReportItem(
                c.CategoryId,
                c.CategoryName,
                c.Products.Count,
                Math.Round(c.Products.Average(p => p.Price), 2),
                c.Products.Max(p => p.Price)
            ))
            .ToListAsync(ct);

        if (minAvgPrice.HasValue)
            data = data.Where(x => x.AveragePrice >= minAvgPrice.Value).ToList();

        return Ok(data.OrderByDescending(x => x.AveragePrice));
    }

    // Отчёт 2: Выручка и число чеков по продавцам за период (COUNT, SUM)
    [HttpGet("employee-sales")]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<IEnumerable<EmployeeSalesReportItem>>> GetEmployeeSales([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct = default)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "Дата 'from' не может быть больше даты 'to'" });

        var receiptsQuery = db.Receipts.AsNoTracking().AsQueryable();
        if (from.HasValue) receiptsQuery = receiptsQuery.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue) receiptsQuery = receiptsQuery.Where(r => r.CreatedAt <= to.Value.AddDays(1).AddTicks(-1));

        var data = await receiptsQuery
            .GroupBy(r => new { r.EmployeeId, r.Employee!.FullName })
            .Select(g => new EmployeeSalesReportItem(
                g.Key.EmployeeId,
                g.Key.FullName,
                g.Count(),
                g.Sum(x => x.TotalAmount)
            ))
            .ToListAsync(ct);

        return Ok(data.OrderByDescending(x => x.TotalRevenue));
    }

    // Отчёт 3: Чистая выручка и операции по способам оплаты за период (COUNT, SUM)
    [HttpGet("payment-methods")]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<IEnumerable<PaymentMethodReportItem>>> GetPaymentMethods([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct = default)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "Дата 'from' не может быть больше даты 'to'" });

        var query = db.Transactions.Include(t => t.Receipt).AsNoTracking().AsQueryable();
        if (from.HasValue) query = query.Where(t => t.Receipt!.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(t => t.Receipt!.CreatedAt <= to.Value.AddDays(1).AddTicks(-1));

        var data = await query
            .GroupBy(t => t.PaymentMethod)
            .Select(g => new PaymentMethodReportItem(
                g.Key,
                g.Count(),
                g.Sum(x => x.AmountPaid - x.ChangeGiven)
            ))
            .ToListAsync(ct);

        return Ok(data.OrderByDescending(x => x.TotalRevenue));
    }

    // Отчёт 4: Сводка заявок на поставку по статусам (COUNT, SUM, MAX)
    [HttpGet("supply-summary")]
    [Authorize(Roles = "Администратор,Кладовщик")]
    public async Task<ActionResult<IEnumerable<SupplySummaryReportItem>>> GetSupplySummary([FromQuery] string? status, CancellationToken ct = default)
    {
        var query = db.OrderRequests.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(o => o.Status == status);

        var data = await query
            .GroupBy(o => o.Status)
            .Select(g => new SupplySummaryReportItem(
                g.Key,
                g.Count(),
                g.Sum(x => x.RequestedQuantity),
                g.Max(x => x.RequestedQuantity)
            ))
            .ToListAsync(ct);

        return Ok(data);
    }
}
