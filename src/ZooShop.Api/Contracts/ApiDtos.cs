using System.ComponentModel.DataAnnotations;

namespace ZooShop.Api.Contracts;

// --- Категории ---
public record CategoryResponse(int CategoryId, string CategoryName, string? Description);
public record UpsertCategoryRequest(
    [Required, StringLength(100, MinimumLength = 2)] string CategoryName,
    [StringLength(255)] string? Description);

// --- Товары ---
public record ProductResponse(
    int ProductId, int CategoryId, string CategoryName,
    string Barcode, string Name, decimal Price, int StockQuantity);

public record UpsertProductRequest(
    [Range(1, int.MaxValue)] int CategoryId,
    [Required, StringLength(50, MinimumLength = 8)] string Barcode,
    [Required, StringLength(150, MinimumLength = 2)] string Name,
    [Range(0.01, 1000000)] decimal Price,
    [Range(0, int.MaxValue)] int StockQuantity);

// --- Сотрудники ---
public record EmployeeResponse(int EmployeeId, string Login, string FullName, string RoleName);

public record CreateEmployeeRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Login,
    [Required, StringLength(45, MinimumLength = 6)] string Password,
    [Required, StringLength(150, MinimumLength = 5)] string FullName,
    [Required] string RoleName);

public record UpdateEmployeeRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Login,
    [Required, StringLength(150, MinimumLength = 5)] string FullName,
    [Required] string RoleName,
    [StringLength(45, MinimumLength = 6)] string? Password);

// --- Чеки и продажа ---
public record ReceiptItemRequest([Range(1, int.MaxValue)] int ProductId, [Range(1, int.MaxValue)] int Quantity);

public record CreateReceiptRequest(
    [Required] string PaymentMethod,
    [Range(0.01, 10000000)] decimal AmountPaid,
    [Required, MinLength(1)] List<ReceiptItemRequest> Items,
    int? EmployeeId = null
);

public record ReceiptItemResponse(int ItemId, int ProductId, string ProductName, int Quantity, decimal Price);
public record TransactionResponse(int TransactionId, string PaymentMethod, decimal AmountPaid, decimal ChangeGiven);

public record ReceiptDetailResponse(
    int ReceiptId, string ReceiptNumber, int EmployeeId, string EmployeeName,
    DateTime CreatedAt, decimal TotalAmount,
    List<ReceiptItemResponse> Items, TransactionResponse? Transaction);

// --- Заявки на поставку ---
public record CreateOrderRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, int.MaxValue)] int RequestedQuantity,
    int? EmployeeId = null);

public record OrderRequestResponse(
    int OrderId, int ProductId, string ProductName,
    int EmployeeId, string EmployeeName,
    int RequestedQuantity, DateTime CreatedAt, string Status);

// --- Журнал аудита ---
public record AuditLogResponse(int LogId, string TableName, string ActionType, int RecordId, DateTime ActionTime, string? Details);

// --- Статистические отчёты ---
public record CategoryPriceReportItem(int CategoryId, string CategoryName, int ProductsCount, decimal AveragePrice, decimal MaxPrice);
public record EmployeeSalesReportItem(int EmployeeId, string FullName, int ReceiptsCount, decimal TotalRevenue);
public record PaymentMethodReportItem(string PaymentMethod, int TransactionsCount, decimal TotalRevenue);
public record SupplySummaryReportItem(string Status, int OrdersCount, int TotalRequestedQuantity, int MaxBatchQuantity);
