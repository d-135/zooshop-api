using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ZooShop.Api.Data.Entities;

[Table("categories")]
public class Category
{
    [Key]
    [Column("category_id")]
    public int CategoryId { get; set; }

    [Required, MaxLength(100)]
    [Column("category_name")]
    public string CategoryName { get; set; } = string.Empty;

    [MaxLength(255)]
    [Column("description")]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

[Table("employees")]
public class Employee
{
    [Key]
    [Column("employee_id")]
    public int EmployeeId { get; set; }

    [Required, MaxLength(50)]
    [Column("login")]
    public string Login { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    [Column("password")]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    [Column("role_name")]
    public string RoleName { get; set; } = "Продавец";

    [Column("is_active")]
    public bool IsActive { get; set; } = true;

    public ICollection<Receipt> Receipts { get; set; } = new List<Receipt>();
    public ICollection<OrderRequest> OrderRequests { get; set; } = new List<OrderRequest>();
}


[Table("products")]
public class Product
{
    [Key]
    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Required, MaxLength(50)]
    [Column("barcode")]
    public string Barcode { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("price")]
    public decimal Price { get; set; }

    [Column("stock_quantity")]
    public int StockQuantity { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category? Category { get; set; }
}

[Table("receipts")]
public class Receipt
{
    [Key]
    [Column("receipt_id")]
    public int ReceiptId { get; set; }

    [Column("employee_id")]
    public int EmployeeId { get; set; }

    [Required, MaxLength(50)]
    [Column("receipt_number")]
    public string ReceiptNumber { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [ForeignKey(nameof(EmployeeId))]
    public Employee? Employee { get; set; }

    public ICollection<ReceiptItem> Items { get; set; } = new List<ReceiptItem>();
    public Transaction? Transaction { get; set; }
}

[Table("receipt_items")]
public class ReceiptItem
{
    [Key]
    [Column("item_id")]
    public int ItemId { get; set; }

    [Column("receipt_id")]
    public int ReceiptId { get; set; }

    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("price_at_sale")]
    public decimal PriceAtSale { get; set; }

    [ForeignKey(nameof(ReceiptId))]
    public Receipt? Receipt { get; set; }

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }
}


[Table("transactions")]
public class Transaction
{
    [Key]
    [Column("transaction_id")]
    public int TransactionId { get; set; }

    [Column("receipts_receipt_id")]
    public int ReceiptId { get; set; }

    [Required, MaxLength(30)]
    [Column("payment_method")]
    public string PaymentMethod { get; set; } = string.Empty;

    [Column("amount_paid")]
    public decimal AmountPaid { get; set; }

    [Column("change_given")]
    public decimal ChangeGiven { get; set; }

    [ForeignKey(nameof(ReceiptId))]
    public Receipt? Receipt { get; set; }
}

[Table("order_request")]
public class OrderRequest
{
    [Key]
    [Column("order_id")]
    public int OrderId { get; set; }

    [Column("product_id")]
    public int ProductId { get; set; }

    [Column("employee_id")]
    public int EmployeeId { get; set; }

    [Column("requested_quantity")]
    public int RequestedQuantity { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Required, MaxLength(50)]
    [Column("status")]
    public string Status { get; set; } = "Ожидание поставки";

    [ForeignKey(nameof(ProductId))]
    public Product? Product { get; set; }

    [ForeignKey(nameof(EmployeeId))]
    public Employee? Employee { get; set; }
}

[Table("audit_logs")]
public class AuditLog
{
    [Key]
    [Column("log_id")]
    public int LogId { get; set; }

    [Column("table_name")]
    public string TableName { get; set; } = string.Empty;

    [Column("action_type")]
    public string ActionType { get; set; } = string.Empty;

    [Column("record_id")]
    public int RecordId { get; set; }

    [Column("action_time")]
    public DateTime ActionTime { get; set; }

    [Column("details")]
    public string? Details { get; set; }
}
