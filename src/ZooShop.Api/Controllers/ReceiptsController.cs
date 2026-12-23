using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Администратор,Продавец")]
public class ReceiptsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? employeeId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.Receipts.Include(r => r.Employee).Include(r => r.Transaction).AsNoTracking().AsQueryable();

        if (from.HasValue) query = query.Where(r => r.CreatedAt >= from.Value);
        if (to.HasValue) query = query.Where(r => r.CreatedAt <= to.Value);
        if (employeeId.HasValue) query = query.Where(r => r.EmployeeId == employeeId.Value);

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderByDescending(r => r.ReceiptId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new
            {
                r.ReceiptId,
                r.ReceiptNumber,
                r.EmployeeId,
                EmployeeName = r.Employee!.FullName,
                r.CreatedAt,
                r.TotalAmount,
                PaymentMethod = r.Transaction != null ? r.Transaction.PaymentMethod : null,
                AmountPaid = r.Transaction != null ? r.Transaction.AmountPaid : 0m,
                ChangeGiven = r.Transaction != null ? r.Transaction.ChangeGiven : 0m
            })
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReceiptDetailResponse>> GetById(int id, CancellationToken ct)
    {
        var r = await db.Receipts
            .Include(x => x.Employee)
            .Include(x => x.Transaction)
            .Include(x => x.Items).ThenInclude(i => i.Product)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReceiptId == id, ct);

        if (r is null) return NotFound();

        // Берём зафиксированную цену на момент продажи (PriceAtSale), а не текущую цену из каталога
        var items = r.Items.Select(i => new ReceiptItemResponse(i.ItemId, i.ProductId, i.Product!.Name, i.Quantity, i.PriceAtSale)).ToList();
        var tx = r.Transaction is null ? null : new TransactionResponse(r.Transaction.TransactionId, r.Transaction.PaymentMethod, r.Transaction.AmountPaid, r.Transaction.ChangeGiven);

        return Ok(new ReceiptDetailResponse(r.ReceiptId, r.ReceiptNumber, r.EmployeeId, r.Employee!.FullName, r.CreatedAt, r.TotalAmount, items, tx));
    }

    [HttpPost]
    public async Task<ActionResult<ReceiptDetailResponse>> Create([FromBody] CreateReceiptRequest req, CancellationToken ct)
    {
        if (req.PaymentMethod != "Карта" && req.PaymentMethod != "Наличные")
            return BadRequest(new { message = "Способ оплаты должен быть 'Карта' или 'Наличные'" });

        var idClaim = User.FindFirstValue("userId") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idClaim, out var empId))
            return Unauthorized(new { message = "Не удалось определить пользователя из токена" });

        var employee = await db.Employees.FirstOrDefaultAsync(e => e.EmployeeId == empId, ct);
        if (employee is null || !employee.IsActive)
            return Unauthorized(new { message = "Сотрудник не найден или заблокирован" });

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        decimal totalAmount = 0;
        var nextReceiptId = await db.GetNextIdAsync("receipts", ct);
        var nextItemId = await db.GetNextIdAsync("receipt_items", ct);
        var receiptItems = new List<ReceiptItem>();
        var itemDtos = new List<ReceiptItemResponse>();

        foreach (var line in req.Items)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.ProductId == line.ProductId, ct);
            if (product is null) return NotFound(new { message = $"Товар ID {line.ProductId} не найден" });

            if (product.StockQuantity < line.Quantity)
                return Conflict(new { message = $"Недостаточный остаток товара '{product.Name}' (в наличии: {product.StockQuantity} шт.)" });

            product.StockQuantity -= line.Quantity;
            totalAmount += product.Price * line.Quantity;

            var ri = new ReceiptItem
            {
                ItemId = nextItemId++,
                ReceiptId = nextReceiptId,
                ProductId = product.ProductId,
                Quantity = line.Quantity,
                PriceAtSale = product.Price
            };
            receiptItems.Add(ri);
            itemDtos.Add(new ReceiptItemResponse(ri.ItemId, product.ProductId, product.Name, line.Quantity, product.Price));
        }

        if (req.AmountPaid < totalAmount)
            return Conflict(new { message = $"Внесённой суммы ({req.AmountPaid}) недостаточно для оплаты чека ({totalAmount})" });

        if (req.PaymentMethod == "Карта" && req.AmountPaid != totalAmount)
            return BadRequest(new { message = "При оплате картой внесённая сумма должна строго совпадать с суммой чека" });

        var changeGiven = req.AmountPaid - totalAmount;
        var receiptNumber = $"CHK-{DateTime.Now.Year}-{nextReceiptId:D4}";

        var receipt = new Receipt
        {
            ReceiptId = nextReceiptId,
            EmployeeId = empId,
            ReceiptNumber = receiptNumber,
            CreatedAt = DateTime.Now,
            TotalAmount = totalAmount
        };

        var txEntity = new Transaction
        {
            TransactionId = await db.GetNextIdAsync("transactions", ct),
            ReceiptId = nextReceiptId,
            PaymentMethod = req.PaymentMethod,
            AmountPaid = req.AmountPaid,
            ChangeGiven = changeGiven
        };

        db.Receipts.Add(receipt);
        db.ReceiptItems.AddRange(receiptItems);
        db.Transactions.Add(txEntity);

        // Единое сохранение всех изменений перед коммитом транзакции
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var result = new ReceiptDetailResponse(
            receipt.ReceiptId, receipt.ReceiptNumber, receipt.EmployeeId, employee.FullName,
            receipt.CreatedAt, receipt.TotalAmount, itemDtos,
            new TransactionResponse(txEntity.TransactionId, txEntity.PaymentMethod, txEntity.AmountPaid, txEntity.ChangeGiven));

        return CreatedAtAction(nameof(GetById), new { id = receipt.ReceiptId }, result);
    }
}
