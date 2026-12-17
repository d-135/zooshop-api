using Microsoft.EntityFrameworkCore;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptItem> ReceiptItems => Set<ReceiptItem>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<OrderRequest> OrderRequests => Set<OrderRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Receipt>()
            .HasOne(r => r.Transaction)
            .WithOne(t => t.Receipt)
            .HasForeignKey<Transaction>(t => t.ReceiptId);
    }

    public async Task<int> GetNextIdAsync(string tableName, CancellationToken ct = default)
    {
        return tableName switch
        {
            "categories" => (await Categories.MaxAsync(x => (int?)x.CategoryId, ct) ?? 0) + 1,
            "employees" => (await Employees.MaxAsync(x => (int?)x.EmployeeId, ct) ?? 0) + 1,
            "products" => (await Products.MaxAsync(x => (int?)x.ProductId, ct) ?? 0) + 1,
            "receipts" => (await Receipts.MaxAsync(x => (int?)x.ReceiptId, ct) ?? 0) + 1,
            "receipt_items" => (await ReceiptItems.MaxAsync(x => (int?)x.ItemId, ct) ?? 0) + 1,
            "transactions" => (await Transactions.MaxAsync(x => (int?)x.TransactionId, ct) ?? 0) + 1,
            "order_request" => (await OrderRequests.MaxAsync(x => (int?)x.OrderId, ct) ?? 0) + 1,
            _ => 1
        };
    }
}
