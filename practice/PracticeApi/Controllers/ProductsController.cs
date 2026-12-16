using Microsoft.AspNetCore.Mvc;
using PracticeApi.Contracts;
using PracticeApi.Services;

namespace PracticeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service)
    {
        _service = service;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Product>> GetAll() => Ok(_service.GetAll());

    [HttpGet("{id:int}")]
    public ActionResult<Product> GetById(int id)
    {
        var product = _service.GetById(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public ActionResult<Product> Create([FromBody] CreateProductRequest request)
    {
        var created = _service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Product> Update(int id, [FromBody] UpdateProductRequest request)
    {
        var updated = _service.Update(id, request);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public ActionResult<Product> Delete(int id)
    {
        return _service.Delete(id) ? NoContent() : NotFound();
    }

    // Покупка товара
    [HttpPost("{id:int}/buy")]
    public ActionResult<Product> Buy(int id, [FromBody] BuyProductRequest request)
    {
        var (status, product) = _service.Buy(id, request.Quantity);

        return status switch
        {
            BuyStatus.InvalidQuantity => BadRequest("Количество должно быть больше 0"),
            BuyStatus.NotFound => NotFound("Товар не найден"),
            BuyStatus.InsufficientStock => Conflict("Недостаточный остаток товара на складе"),
            BuyStatus.Success => Ok(product),
            _ => BadRequest()
        };
    }

    // Статистика товаров
    [HttpGet("stats")]
    public ActionResult<ProductStatsResponse> GetStats()
    {
        return Ok(_service.GetStats());
    }
}
