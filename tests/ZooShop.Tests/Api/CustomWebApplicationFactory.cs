using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZooShop.Api.Data;
using ZooShop.Api.Data.Entities;

namespace ZooShop.Tests.Api;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"ZooShopTestDb_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Environment.SetEnvironmentVariable("JWT_SECRET", "ZooShop_Test_Secret_Key_At_Least_32_Chars_Long!");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "ZooShopApi");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "ZooShopClient");
        Environment.SetEnvironmentVariable("JWT_EXPIRES_MINUTES", "60");

        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Employee>>();

            db.Database.EnsureCreated();
            SeedTestData(db, hasher);
        });
    }

    private static void SeedTestData(AppDbContext db, IPasswordHasher<Employee> hasher)
    {
        if (db.Employees.Any()) return;

        var admin = new Employee { EmployeeId = 1, Login = "admin_test", FullName = "Админ Тестовый", RoleName = "Администратор", IsActive = true };
        admin.Password = hasher.HashPassword(admin, "admin123");

        var seller = new Employee { EmployeeId = 2, Login = "seller_test", FullName = "Продавец Тестовый", RoleName = "Продавец", IsActive = true };
        seller.Password = hasher.HashPassword(seller, "seller123");

        var storekeeper = new Employee { EmployeeId = 3, Login = "storekeeper_test", FullName = "Кладовщик Тестовый", RoleName = "Кладовщик", IsActive = true };
        storekeeper.Password = hasher.HashPassword(storekeeper, "store123");
        db.Employees.Add(storekeeper);

        db.Employees.AddRange(admin, seller);

        db.Categories.Add(new Category { CategoryId = 1, CategoryName = "Корма", Description = "Тестовая категория" });
        db.Products.AddRange(
            new Product { ProductId = 1, CategoryId = 1, Barcode = "4600000000001", Name = "Корм Эконом", Price = 1000m, StockQuantity = 10 },
            new Product { ProductId = 2, CategoryId = 1, Barcode = "4600000000002", Name = "Корм Премиум", Price = 2000m, StockQuantity = 5 }
        );

        db.SaveChanges();
    }
}
