using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;
using Microsoft.AspNetCore.Authorization;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] int? categoryId, [FromQuery] bool? inStock, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.Products.Include(p => p.Category).AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search) || p.Barcode.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);
        if (inStock == true)
            query = query.Where(p => p.StockQuantity > 0);

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderBy(p => p.ProductId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductResponse(p.ProductId, p.CategoryId, p.Category!.CategoryName, p.Barcode, p.Name, p.Price, p.StockQuantity))
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponse>> GetById(int id, CancellationToken ct)
    {
        var p = await db.Products.Include(x => x.Category).AsNoTracking().FirstOrDefaultAsync(x => x.ProductId == id, ct);
        return p is null
            ? NotFound()
            : Ok(new ProductResponse(p.ProductId, p.CategoryId, p.Category!.CategoryName, p.Barcode, p.Name, p.Price, p.StockQuantity));
    }

        [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<ProductResponse>> Create([FromBody] UpsertProductRequest req, CancellationToken ct)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.CategoryId == req.CategoryId, ct);
        if (category is null) return BadRequest(new { message = "Указанная категория не существует" });

        var trimmedBarcode = req.Barcode.Trim();
        if (await db.Products.AnyAsync(p => p.Barcode == trimmedBarcode, ct))
            return Conflict(new { message = "Товар с таким штрих-кодом уже существует" });

        var entity = new Product
        {
            ProductId = await db.GetNextIdAsync("products", ct),
            CategoryId = req.CategoryId,
            Barcode = trimmedBarcode,
            Name = req.Name.Trim(),
            Price = req.Price,
            StockQuantity = req.StockQuantity
        };

        db.Products.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = new ProductResponse(entity.ProductId, entity.CategoryId, category.CategoryName, entity.Barcode, entity.Name, entity.Price, entity.StockQuantity);
        return CreatedAtAction(nameof(GetById), new { id = entity.ProductId }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<ProductResponse>> Update(int id, [FromBody] UpsertProductRequest req, CancellationToken ct)
    {
        var entity = await db.Products.FirstOrDefaultAsync(p => p.ProductId == id, ct);
        if (entity is null) return NotFound();

        var category = await db.Categories.FirstOrDefaultAsync(c => c.CategoryId == req.CategoryId, ct);
        if (category is null) return BadRequest(new { message = "Указанная категория не существует" });

        var trimmedBarcode = req.Barcode.Trim();
        if (await db.Products.AnyAsync(p => p.Barcode == trimmedBarcode && p.ProductId != id, ct))
            return Conflict(new { message = "Товар с таким штрих-кодом уже существует" });

        entity.CategoryId = req.CategoryId;
        entity.Barcode = trimmedBarcode;
        entity.Name = req.Name.Trim();
        entity.Price = req.Price;
        entity.StockQuantity = req.StockQuantity;

        await db.SaveChangesAsync(ct);

        return Ok(new ProductResponse(entity.ProductId, entity.CategoryId, category.CategoryName, entity.Barcode, entity.Name, entity.Price, entity.StockQuantity));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entity = await db.Products.FirstOrDefaultAsync(p => p.ProductId == id, ct);
        if (entity is null) return NotFound();

        if (await db.ReceiptItems.AnyAsync(ri => ri.ProductId == id, ct) || await db.OrderRequests.AnyAsync(o => o.ProductId == id, ct))
            return Conflict(new { message = "Нельзя удалить товар, который участвует в чеках или заявках" });

        db.Products.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

}
