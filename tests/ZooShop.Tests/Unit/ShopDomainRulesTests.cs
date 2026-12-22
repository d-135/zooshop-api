using Xunit;
using ZooShop.Api.Services;

namespace ZooShop.Tests.Unit;

public class ShopDomainRulesTests
{
    // T-01, T-02, T-03: Расчёт суммы чека и сдачи
    [Theory]
    [InlineData("Наличные", 1000, 830, 170)] // T-01: наличные со сдачей
    [InlineData("Наличные", 650, 650, 0)]    // T-02: наличные без сдачи
    [InlineData("Карта", 1850, 1850, 0)]     // T-03: оплата картой
    public void CalculatePayment_ValidInputs_ReturnsExpectedTotalAndChange(
        string method, decimal paid, decimal expectedTotal, decimal expectedChange)
    {
        // Arrange
        var items = new List<(decimal Price, int Quantity)> { (expectedTotal, 1) };

        // Act
        var (total, change) = ShopDomainRules.CalculatePayment(items, method, paid);

        // Assert
        Assert.Equal(expectedTotal, total);
        Assert.Equal(expectedChange, change);
    }

    // T-04: Бизнес-запрет — нехватка денег при оплате
    [Fact]
    public void CalculatePayment_InsufficientAmount_ThrowsInvalidOperationException()
    {
        // Arrange
        var items = new List<(decimal Price, int Quantity)> { (500m, 2) }; // Итого 1000

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ShopDomainRules.CalculatePayment(items, "Наличные", 999m));
    }

    // T-05: Бизнес-запрет — оплата картой с суммой больше чека
    [Fact]
    public void CalculatePayment_CardOverpayment_ThrowsArgumentException()
    {
        // Arrange
        var items = new List<(decimal Price, int Quantity)> { (1000m, 1) };

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            ShopDomainRules.CalculatePayment(items, "Карта", 1200m));
    }

    // T-06: Граничный случай списания товара в ноль
    [Fact]
    public void DeductStock_ExactAvailableQuantity_ReturnsZero()
    {
        // Arrange
        int initialStock = 5;

        // Act
        int remaining = ShopDomainRules.DeductStock(initialStock, 5);

        // Assert
        Assert.Equal(0, remaining);
    }

    // T-07: Бизнес-запрет — продажа при недостаточном остатке
    [Fact]
    public void DeductStock_InsufficientStock_ThrowsInvalidOperationException()
    {
        // Arrange
        int initialStock = 2;

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ShopDomainRules.DeductStock(initialStock, 3));
    }

    // T-08: Бизнес-запрет — изменение статуса уже закрытой заявки на поставку
    [Theory]
    [InlineData("Поступил на склад")]
    [InlineData("Отменена")]
    public void TransitOrderStatus_ClosedOrder_ThrowsInvalidOperationException(string closedStatus)
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ShopDomainRules.TransitOrderStatus(closedStatus, "Поступил на склад"));
    }
}
