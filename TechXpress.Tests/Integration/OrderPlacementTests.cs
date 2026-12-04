using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Entities;
using TechXpress.Services.Implementations;
using TechXpress.Services.Models;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Integration;

// Real Unit of Work + real repositories + a real (in-memory SQLite) database.
public class OrderPlacementTests : IDisposable
{
    private readonly SqliteDb _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<TechXpress.Services.Common.ServiceResult<Order>> PlaceAsync(
        string userId, params CartItem[] items)
    {
        using var uow = _db.NewUnitOfWork();
        return await new OrderService(uow).PlaceOrderAsync(userId, "12 Nile Street, Cairo", items);
    }

    private async Task<int> StockOfAsync(int productId)
    {
        await using var context = _db.NewContext();
        return (await context.Products.SingleAsync(p => p.Id == productId)).StockQuantity;
    }

    private async Task<int> OrderCountAsync()
    {
        await using var context = _db.NewContext();
        return await context.Orders.CountAsync();
    }

    // TC-19
    [Fact]
    public async Task PlaceOrder_CreatesAPendingOrder_AndReducesTheStock()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.LaptopId, Quantity = 2 },
            new CartItem { ProductId = seed.PhoneId, Quantity = 1 });

        Assert.True(result.Succeeded, result.Error);

        await using var check = _db.NewContext();
        var order = await check.Orders.Include(o => o.OrderDetails).SingleAsync();
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(seed.UserId, order.UserId);
        Assert.Equal(2500m, order.TotalAmount);   // 2 x 1,000 + 1 x 500
        Assert.Equal(2, order.OrderDetails.Count);

        Assert.Equal(3, await StockOfAsync(seed.LaptopId));   // 5 - 2
        Assert.Equal(1, await StockOfAsync(seed.PhoneId));    // 2 - 1
    }

    // TC-21
    [Fact]
    public async Task PlaceOrder_QuantityAboveStock_FailsAndCreatesNoOrder()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.PhoneId, Quantity = 3 });   // only 2 in stock

        Assert.False(result.Succeeded);
        Assert.Contains("Not enough stock", result.Error);
        Assert.Equal(0, await OrderCountAsync());
        Assert.Equal(2, await StockOfAsync(seed.PhoneId));
    }

    // TC-20: the second item has no stock, so nothing at all may be saved
    [Fact]
    public async Task PlaceOrder_SecondItemWithoutStock_SavesNothing()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.LaptopId, Quantity = 1 },    // in stock
            new CartItem { ProductId = seed.PhoneId, Quantity = 10 });   // not enough

        Assert.False(result.Succeeded);
        Assert.Equal(0, await OrderCountAsync());
        Assert.Equal(5, await StockOfAsync(seed.LaptopId));   // the first item is untouched
        Assert.Equal(2, await StockOfAsync(seed.PhoneId));
    }

    // TC-20: the save itself fails (a user that does not exist breaks the foreign key)
    [Fact]
    public async Task PlaceOrder_WhenTheSaveFails_RollsBackTheOrderAndTheStockChange()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync("user-that-does-not-exist",
            new CartItem { ProductId = seed.LaptopId, Quantity = 2 });

        Assert.False(result.Succeeded);
        Assert.Equal(0, await OrderCountAsync());
        Assert.Equal(5, await StockOfAsync(seed.LaptopId));
    }

    // TC-44: the browser says the laptop costs 1. The server reads the real price.
    [Fact]
    public async Task PlaceOrder_IgnoresThePriceSentByTheBrowser()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.LaptopId, Quantity = 1, UnitPrice = 1m, Name = "Hacked" });

        Assert.True(result.Succeeded, result.Error);

        await using var check = _db.NewContext();
        var order = await check.Orders.Include(o => o.OrderDetails).SingleAsync();
        Assert.Equal(1000m, order.TotalAmount);
        Assert.Equal(1000m, order.OrderDetails.Single().UnitPrice);
    }

    [Fact]
    public async Task PlaceOrder_AppliesTheDiscountToTheSavedTotal()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.WorkstationId, Quantity = 2 });   // 60,000 -> 10% off

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(54000m, result.Value!.TotalAmount);
    }

    [Fact]
    public async Task PlaceOrder_SameProductTwiceInTheCart_BecomesOneOrderLine()
    {
        var seed = await _db.SeedAsync();

        var result = await PlaceAsync(seed.UserId,
            new CartItem { ProductId = seed.LaptopId, Quantity = 1 },
            new CartItem { ProductId = seed.LaptopId, Quantity = 2 });

        Assert.True(result.Succeeded, result.Error);

        await using var check = _db.NewContext();
        var line = await check.OrderDetails.SingleAsync();
        Assert.Equal(3, line.Quantity);
        Assert.Equal(2, await StockOfAsync(seed.LaptopId));
    }

    // TC-22 and TC-23
    [Fact]
    public async Task Orders_EachCustomerOnlySeesTheirOwn()
    {
        var seed = await _db.SeedAsync();
        await PlaceAsync(seed.UserId, new CartItem { ProductId = seed.LaptopId, Quantity = 1 });
        await PlaceAsync(seed.UserId, new CartItem { ProductId = seed.LaptopId, Quantity = 1 });
        var othersOrder = await PlaceAsync(seed.OtherUserId, new CartItem { ProductId = seed.PhoneId, Quantity = 1 });

        using var uow = _db.NewUnitOfWork();
        var service = new OrderService(uow);

        var mine = (await service.GetOrdersByUserAsync(seed.UserId)).ToList();
        Assert.Equal(2, mine.Count);
        Assert.All(mine, o => Assert.Equal(seed.UserId, o.UserId));

        Assert.Null(await service.GetOrderForUserAsync(othersOrder.Value!.Id, seed.UserId));
        Assert.NotNull(await service.GetOrderForUserAsync(othersOrder.Value!.Id, seed.OtherUserId));
    }

    // TC-26 (with a real database)
    [Fact]
    public async Task CancelOrder_PutsTheStockBackAndMarksTheOrderCancelled()
    {
        var seed = await _db.SeedAsync();
        var placed = await PlaceAsync(seed.UserId, new CartItem { ProductId = seed.LaptopId, Quantity = 3 });
        Assert.Equal(2, await StockOfAsync(seed.LaptopId));

        using (var uow = _db.NewUnitOfWork())
        {
            var cancelled = await new OrderService(uow).CancelOrderAsync(placed.Value!.Id, seed.UserId);
            Assert.True(cancelled.Succeeded, cancelled.Error);
        }

        await using var check = _db.NewContext();
        Assert.Equal(OrderStatus.Cancelled, (await check.Orders.SingleAsync()).Status);
        Assert.Equal(5, await StockOfAsync(seed.LaptopId));
    }

    [Fact]
    public async Task CancelOrder_CannotBeDoneByAnotherCustomer()
    {
        var seed = await _db.SeedAsync();
        var placed = await PlaceAsync(seed.UserId, new CartItem { ProductId = seed.LaptopId, Quantity = 1 });

        using (var uow = _db.NewUnitOfWork())
        {
            var result = await new OrderService(uow).CancelOrderAsync(placed.Value!.Id, seed.OtherUserId);
            Assert.False(result.Succeeded);
        }

        await using var check = _db.NewContext();
        Assert.Equal(OrderStatus.Pending, (await check.Orders.SingleAsync()).Status);
        Assert.Equal(4, await StockOfAsync(seed.LaptopId));
    }
}
