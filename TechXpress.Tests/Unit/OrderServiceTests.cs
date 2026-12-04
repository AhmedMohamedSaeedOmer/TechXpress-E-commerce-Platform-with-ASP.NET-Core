using Moq;
using TechXpress.Data.Entities;
using TechXpress.Services.Common;
using TechXpress.Services.Implementations;
using TechXpress.Services.Models;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Unit;

public class OrderServiceTests
{
    private const string UserId = "user-1";

    private readonly UowMocks _m = new();

    private OrderService CreateService() => new(_m.Uow.Object);

    private Order GivenOrder(string status, Product? product = null, int quantity = 2, string userId = UserId)
    {
        product ??= TestData.NewProduct(id: 1, stock: 3);
        var order = TestData.NewOrder(product, quantity, status, userId);
        _m.Orders.Setup(o => o.GetWithDetailsAsync(order.Id)).ReturnsAsync(order);
        return order;
    }

    // ---------- placing an order: input checks (nothing is started or saved) ----------

    [Fact]
    public async Task PlaceOrder_EmptyCart_FailsWithoutStartingATransaction()
    {
        var result = await CreateService().PlaceOrderAsync(UserId, "12 Nile Street", new List<CartItem>());

        Assert.False(result.Succeeded);
        _m.Uow.Verify(u => u.BeginTransactionAsync(), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PlaceOrder_MissingShippingAddress_Fails(string address)
    {
        var items = new List<CartItem> { new() { ProductId = 1, Quantity = 1 } };

        var result = await CreateService().PlaceOrderAsync(UserId, address, items);

        Assert.False(result.Succeeded);
        _m.Uow.Verify(u => u.BeginTransactionAsync(), Times.Never);
    }

    // ---------- status changes ----------

    [Fact]
    public async Task UpdateStatus_AllowedTransition_SavesTheNewStatus()
    {
        var order = GivenOrder(OrderStatus.Paid);

        var result = await CreateService().UpdateStatusAsync(1, OrderStatus.Shipped);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(OrderStatus.Shipped, order.Status);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Paid)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Paid, OrderStatus.Pending)]
    public async Task UpdateStatus_NotAllowedTransition_FailsAndKeepsTheStatus(string from, string to)
    {
        var order = GivenOrder(from);

        var result = await CreateService().UpdateStatusAsync(1, to);

        Assert.False(result.Succeeded);
        Assert.Equal(from, order.Status);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateStatus_UnknownStatus_Fails()
    {
        GivenOrder(OrderStatus.Paid);

        var result = await CreateService().UpdateStatusAsync(1, "Lost");

        Assert.False(result.Succeeded);
        Assert.Equal("Invalid status.", result.Error);
    }

    [Fact]
    public async Task UpdateStatus_OrderDoesNotExist_Fails()
    {
        var result = await CreateService().UpdateStatusAsync(404, OrderStatus.Shipped);

        Assert.False(result.Succeeded);
        Assert.Equal("Order not found.", result.Error);
    }

    // ---------- cancelling ----------

    // TC-26 (service part)
    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Paid)]
    public async Task Cancel_PendingOrPaidOrder_RestoresStockAndMarksCancelled(string status)
    {
        var product = TestData.NewProduct(id: 1, stock: 3);
        var order = GivenOrder(status, product, quantity: 2);

        var result = await CreateService().CancelOrderAsync(1);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(5, product.StockQuantity);   // 3 + 2 given back
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public async Task Cancel_OrderThatLeftTheWarehouseOrIsAlreadyCancelled_FailsAndKeepsTheStock(string status)
    {
        var product = TestData.NewProduct(id: 1, stock: 3);
        var order = GivenOrder(status, product, quantity: 2);

        var result = await CreateService().CancelOrderAsync(1);

        Assert.False(result.Succeeded);
        Assert.Equal(status, order.Status);
        Assert.Equal(3, product.StockQuantity);
    }

    [Fact]
    public async Task Cancel_OrderOfAnotherCustomer_FailsAsNotFound()
    {
        var product = TestData.NewProduct(id: 1, stock: 3);
        var order = GivenOrder(OrderStatus.Pending, product, userId: "someone-else");

        var result = await CreateService().CancelOrderAsync(1, UserId);

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(3, product.StockQuantity);
    }

    [Fact]
    public async Task UpdateStatus_ToCancelled_AlsoRestoresTheStock()
    {
        var product = TestData.NewProduct(id: 1, stock: 3);
        var order = GivenOrder(OrderStatus.Paid, product, quantity: 2);

        var result = await CreateService().UpdateStatusAsync(1, OrderStatus.Cancelled);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(5, product.StockQuantity);
    }

    // ---------- marking as paid ----------

    [Fact]
    public async Task MarkAsPaid_PendingOrder_BecomesPaid()
    {
        var order = GivenOrder(OrderStatus.Pending);

        var result = await CreateService().MarkAsPaidAsync(1);

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Paid)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped)]
    public async Task MarkAsPaid_OrderThatIsNotPending_Fails(string status)
    {
        var order = GivenOrder(status);

        var result = await CreateService().MarkAsPaidAsync(1);

        Assert.False(result.Succeeded);
        Assert.Equal(status, order.Status);
    }
}

public class OrderStatusRulesTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, new[] { OrderStatus.Paid, OrderStatus.Cancelled })]
    [InlineData(OrderStatus.Paid, new[] { OrderStatus.Shipped, OrderStatus.Cancelled })]
    [InlineData(OrderStatus.Shipped, new[] { OrderStatus.Delivered })]
    public void NextStatuses_FollowTheStateDiagram(string current, string[] expected)
    {
        Assert.Equal(expected, OrderStatusRules.NextStatuses(current));
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData("Unknown")]
    public void NextStatuses_FinalOrUnknownStatus_HasNoNextStep(string current)
    {
        Assert.Empty(OrderStatusRules.NextStatuses(current));
    }
}
