using TechXpress.Data.Entities;

namespace TechXpress.Tests.Helpers;

public static class TestData
{
    public static Product NewProduct(
        int id = 1, string name = "Laptop", decimal price = 1000m, int stock = 10, int categoryId = 1) =>
        new()
        {
            Id = id,
            Name = name,
            Price = price,
            StockQuantity = stock,
            CategoryId = categoryId
        };

    // An order with one line. The total is the line total unless you pass a different one
    // (for example a discounted total).
    public static Order NewOrder(
        Product product, int quantity, string status = OrderStatus.Pending,
        string userId = "user-1", decimal? total = null, int id = 1)
    {
        var order = new Order
        {
            Id = id,
            UserId = userId,
            Status = status,
            ShippingAddress = "12 Nile Street, Cairo",
            OrderDate = DateTime.UtcNow
        };

        order.OrderDetails.Add(new OrderDetail
        {
            OrderId = id,
            ProductId = product.Id,
            Product = product,
            Quantity = quantity,
            UnitPrice = product.Price
        });

        order.TotalAmount = total ?? product.Price * quantity;
        return order;
    }
}
