using System.ComponentModel.DataAnnotations;

namespace PracticeApi.Contracts;

public record Product(int Id, string Name, decimal Price, int Stock);

public record CreateProductRequest(
    [Required(ErrorMessage = "Название товара обязательно")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Длина названия должна быть от 2 до 100 символов")]
    string Name,

    [Range(0.01, 1000000, ErrorMessage = "Цена должна быть от 0.01 до 1 000 000")]
    decimal Price,

    [Range(0, int.MaxValue, ErrorMessage = "Остаток не может быть отрицательным")]
    int Stock
);

public record UpdateProductRequest(
    [Required(ErrorMessage = "Название товара обязательно")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Длина названия должна быть от 2 до 100 символов")]
    string Name,

    [Range(0.01, 1000000, ErrorMessage = "Цена должна быть от 0.01 до 1 000 000")]
    decimal Price,

    [Range(0, int.MaxValue, ErrorMessage = "Остаток не может быть отрицательным")]
    int Stock
);

public record BuyProductRequest(int Quantity);

public record ProductStatsResponse(
    int TotalCount,
    int TotalStock,
    decimal AvgPrice,
    decimal MaxPrice
);
