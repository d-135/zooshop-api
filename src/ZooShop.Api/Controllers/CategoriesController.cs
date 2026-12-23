using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Contracts;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
    return BadRequest(new { message = "Параметр page должен быть >= 1, а pageSize — от 1 до 100." });

        var query = db.Categories.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.CategoryName.Contains(search.Trim()));

        var totalCount = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.CategoryId)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CategoryResponse(c.CategoryId, c.CategoryName, c.Description))
            .ToListAsync(ct);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> GetById(int id, CancellationToken ct)
    {
        var cat = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryId == id, ct);
        return cat is null ? NotFound() : Ok(new CategoryResponse(cat.CategoryId, cat.CategoryName, cat.Description));
    }

    [HttpPost]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<CategoryResponse>> Create([FromBody] UpsertCategoryRequest req, CancellationToken ct)
    {
        var trimmedName = req.CategoryName.Trim();

        if (await db.Categories.AnyAsync(c => c.CategoryName == trimmedName, ct))
            return Conflict(new { message = "Категория с таким названием уже существует" });

        var entity = new Category
        {
            CategoryId = await db.GetNextIdAsync("categories", ct),
            CategoryName = trimmedName,
            Description = req.Description?.Trim()
        };

        db.Categories.Add(entity);
        await db.SaveChangesAsync(ct);

        var dto = new CategoryResponse(entity.CategoryId, entity.CategoryName, entity.Description);
        return CreatedAtAction(nameof(GetById), new { id = entity.CategoryId }, dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<ActionResult<CategoryResponse>> Update(int id, [FromBody] UpsertCategoryRequest req, CancellationToken ct)
    {
        var entity = await db.Categories.FirstOrDefaultAsync(c => c.CategoryId == id, ct);
        if (entity is null) return NotFound();

        var trimmedName = req.CategoryName.Trim();

        if (await db.Categories.AnyAsync(c => c.CategoryName == trimmedName && c.CategoryId != id, ct))
            return Conflict(new { message = "Категория с таким названием уже существует" });

        entity.CategoryName = trimmedName;
        entity.Description = req.Description?.Trim();
        await db.SaveChangesAsync(ct);

        return Ok(new CategoryResponse(entity.CategoryId, entity.CategoryName, entity.Description));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Администратор")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entity = await db.Categories.FirstOrDefaultAsync(c => c.CategoryId == id, ct);
        if (entity is null) return NotFound();

        if (await db.Products.AnyAsync(p => p.CategoryId == id, ct))
            return Conflict(new { message = "Нельзя удалить категорию, к которой привязаны товары" });

        db.Categories.Remove(entity);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
