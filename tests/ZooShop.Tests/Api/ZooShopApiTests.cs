using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;
using ZooShop.Api.Contracts;
using ZooShop.Api.Contracts.Auth;

namespace ZooShop.Tests.Api;

public class ZooShopApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ZooShopApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<string> GetTokenAsync(string login, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(login, password));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return auth!.AccessToken;
    }

    // T-09: Запрос без токена -> 401 Unauthorized
    [Fact]
    public async Task GetProducts_WithoutToken_Returns401Unauthorized()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // T-10: Создание категории с чужой ролью (Продавец) -> 403 Forbidden
    [Fact]
    public async Task CreateCategory_WithSellerRole_Returns403Forbidden()
    {
        var token = await GetTokenAsync("seller_test", "seller123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.PostAsJsonAsync("/api/categories", new UpsertCategoryRequest("Игрушки", "Описание"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // T-11 и T-14: Создание (201) и удаление (204) категории Администратором
    [Fact]
    public async Task CreateAndDeleteCategory_WithAdminRole_Returns201And204()
    {
        var token = await GetTokenAsync("admin_test", "admin123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create -> 201
        var createResponse = await _client.PostAsJsonAsync("/api/categories", new UpsertCategoryRequest("Амуниция", "Ошейники"));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CategoryResponse>();
        Assert.NotNull(created);
        Assert.True(created.CategoryId > 0);

        // Delete -> 204
        var deleteResponse = await _client.DeleteAsync($"/api/categories/{created.CategoryId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }

    // T-12: Ошибка валидации при создании товара -> 400 Bad Request
    [Fact]
    public async Task CreateProduct_InvalidData_Returns400BadRequest()
    {
        var token = await GetTokenAsync("admin_test", "admin123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var invalidProduct = new UpsertProductRequest(1, "123", "А", -10m, -1);
        var response = await _client.PostAsJsonAsync("/api/products", invalidProduct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // T-13: Запрос несуществующего товара -> 404 Not Found
    [Fact]
    public async Task GetProductById_NonExistentId_Returns404NotFound()
    {
        var token = await GetTokenAsync("admin_test", "admin123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/products/9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // T-15: Получение аналитического отчёта по ценам (AVG, MAX) -> 200 OK
    [Fact]
    public async Task GetCategoryPricesReport_ReturnsExpectedAvgAndMax()
    {
        var token = await GetTokenAsync("admin_test", "admin123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/reports/category-prices");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var report = await response.Content.ReadFromJsonAsync<List<CategoryPriceReportItem>>();
        Assert.NotNull(report);
        Assert.Single(report);
        Assert.Equal(1500m, report[0].AveragePrice);
        Assert.Equal(2000m, report[0].MaxPrice);
    }
      // Регрессионный тест для Issue #12: некорректные параметры пагинации -> 400 Bad Request
    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 101)]
    public async Task GetProducts_InvalidPagination_Returns400BadRequest(int page, int pageSize)
    {
        var token = await GetTokenAsync("admin_test", "admin123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync($"/api/products?page={page}&pageSize={pageSize}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    // Регрессионный тест для Issue #11: доступ Кладовщика к supply-summary -> 200 OK
    [Fact]
    public async Task GetSupplySummary_WithStorekeeperRole_Returns200Ok()
    {
        var token = await GetTokenAsync("storekeeper_test", "store123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/reports/supply-summary");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
        // Регрессионный тест для Issue #10: запрет на изменение и удаление товаров для роли Продавец -> 403 Forbidden
    [Fact]
    public async Task ModifyOrDeleteProduct_WithSellerRole_Returns403Forbidden()
    {
        var token = await GetTokenAsync("seller_test", "seller123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createResp = await _client.PostAsJsonAsync("/api/products", new UpsertProductRequest(1, "4609999999999", "Новый корм", 500m, 5));
        Assert.Equal(HttpStatusCode.Forbidden, createResp.StatusCode);

        var updateResp = await _client.PutAsJsonAsync("/api/products/1", new UpsertProductRequest(1, "4600000000001", "Корм Эконом", 900m, 10));
        Assert.Equal(HttpStatusCode.Forbidden, updateResp.StatusCode);

        var deleteResp = await _client.DeleteAsync("/api/products/1");
        Assert.Equal(HttpStatusCode.Forbidden, deleteResp.StatusCode);
    }



}
