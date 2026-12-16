using PracticeApi.Contracts;

namespace PracticeApi.Services;

public class ProductService : IProductService
{
    private readonly List<Product> _products = new()
    {
        new(1, "Корм Royal Canin 2 кг", 1850.00m, 10),
        new(2, "Игрушка мышь плюшевая", 180.00m, 5)
    };

    public IEnumerable<Product> GetAll() => _products;

    public Product? GetById(int id) => _products.FirstOrDefault(p => p.Id == id);

    public Product Create(CreateProductRequest request)
    {
        var nextId = _products.Count == 0 ? 1 : _products.Max(p => p.Id) + 1;
        var product = new Product(nextId, request.Name.Trim(), request.Price, request.Stock);
        _products.Add(product);
        return product;
    }

    public Product? Update(int id, UpdateProductRequest request)
    {
        var index = _products.FindIndex(p => p.Id == id);
        if (index == -1) return null;

        var updated = new Product(id, request.Name.Trim(), request.Price, request.Stock);
        _products[index] = updated;
        return updated;
    }

    public bool Delete(int id)
    {
        var product = GetById(id);
        if (product is null) return false;

        _products.Remove(product);
        return true;
    }

    public (BuyStatus Status, Product? Product) Buy(int id, int quantity)
    {
        if (quantity <= 0)
            return (BuyStatus.InvalidQuantity, null);

        var index = _products.FindIndex(p => p.Id == id);
        if (index == -1)
            return (BuyStatus.NotFound, null);

        var current = _products[index];
        if (quantity > current.Stock)
            return (BuyStatus.InsufficientStock, null);

        var updated = current with { Stock = current.Stock - quantity };
        _products[index] = updated;
        return (BuyStatus.Success, updated);
    }

    public ProductStatsResponse GetStats()
    {
        if (_products.Count == 0)
            return new ProductStatsResponse(0, 0, 0m, 0m);

        var totalCount = _products.Count;
        var totalStock = _products.Sum(p => p.Stock);
        var avgPrice = Math.Round(_products.Average(p => p.Price), 2);
        var maxPrice = _products.Max(p => p.Price);

        return new ProductStatsResponse(totalCount, totalStock, avgPrice, maxPrice);
    }
}
