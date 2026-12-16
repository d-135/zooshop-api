using PracticeApi.Contracts;

namespace PracticeApi.Services;

public enum BuyStatus
{
    Success,
    NotFound,
    InvalidQuantity,
    InsufficientStock
}

public interface IProductService
{
    IEnumerable<Product> GetAll();
    Product? GetById(int id);
    Product Create(CreateProductRequest request);
    Product? Update(int id, UpdateProductRequest request);
    bool Delete(int id);
    (BuyStatus Status, Product? Product) Buy(int id, int quantity);
    ProductStatsResponse GetStats();
}
