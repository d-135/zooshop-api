namespace ZooShop.Api.Services;

public static class ShopDomainRules
{
    public static (decimal Total, decimal Change) CalculatePayment(
        IEnumerable<(decimal Price, int Quantity)> items,
        string paymentMethod,
        decimal amountPaid)
    {
        var total = items.Sum(i => i.Price * i.Quantity);
        if (total <= 0)
            throw new ArgumentException("Сумма чека должна быть больше нуля");

        if (amountPaid < total)
            throw new InvalidOperationException("Внесённой суммы недостаточно для оплаты чека");

        if (paymentMethod == "Карта" && amountPaid != total)
            throw new ArgumentException("При оплате картой сумма должна точно совпадать с итогом чека");

        return (total, amountPaid - total);
    }

    public static int DeductStock(int currentStock, int requestedQuantity)
    {
        if (requestedQuantity <= 0)
            throw new ArgumentException("Количество должно быть больше нуля");

        if (currentStock < requestedQuantity)
            throw new InvalidOperationException("Недостаточный остаток товара на складе");

        return currentStock - requestedQuantity;
    }

    public static string TransitOrderStatus(string currentStatus, string targetStatus)
    {
        if (currentStatus != "Ожидание поставки")
            throw new InvalidOperationException($"Нельзя изменить статус заявки из '{currentStatus}'");

        return targetStatus;
    }
}
