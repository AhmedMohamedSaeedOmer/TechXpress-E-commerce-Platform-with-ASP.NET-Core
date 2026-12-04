using Moq;
using TechXpress.Data.Entities;
using TechXpress.Services.Implementations;
using TechXpress.Services.Models;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Unit;

public class CartServiceTests
{
    private readonly UowMocks _m = new();
    private readonly InMemoryCartStorage _storage = new();

    private CartService CreateService() => new(_storage, _m.Uow.Object);

    private Product GivenProduct(int id = 1, string name = "Laptop", decimal price = 1000m, int stock = 10)
    {
        var product = TestData.NewProduct(id, name, price, stock);
        _m.Products.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(product);
        return product;
    }

    // TC-13
    [Fact]
    public async Task AddItem_SameProductTwice_KeepsOneLineWithQuantityTwo()
    {
        GivenProduct();
        var service = CreateService();

        await service.AddItemAsync(1);
        await service.AddItemAsync(1);

        var cart = service.GetCart();
        var line = Assert.Single(cart.Items);
        Assert.Equal(2, line.Quantity);
    }

    // TC-17
    [Fact]
    public async Task AddItem_OutOfStockProduct_FailsAndAddsNothing()
    {
        GivenProduct(stock: 0);
        var service = CreateService();

        var result = await service.AddItemAsync(1);

        Assert.False(result.Succeeded);
        Assert.Equal("This product is out of stock", result.Error);
        Assert.Empty(service.GetCart().Items);
    }

    [Fact]
    public async Task AddItem_MoreThanStock_FailsAndKeepsCartUnchanged()
    {
        GivenProduct(stock: 3);
        var service = CreateService();

        await service.AddItemAsync(1, 2);
        var result = await service.AddItemAsync(1, 2);   // 2 + 2 = 4 > 3

        Assert.False(result.Succeeded);
        Assert.Equal(2, Assert.Single(service.GetCart().Items).Quantity);
    }

    [Fact]
    public async Task AddItem_UnknownProduct_Fails()
    {
        var service = CreateService();

        var result = await service.AddItemAsync(999);

        Assert.False(result.Succeeded);
        Assert.Empty(service.GetCart().Items);
    }

    [Fact]
    public async Task AddItem_QuantityBelowOne_Fails()
    {
        GivenProduct();
        var service = CreateService();

        var result = await service.AddItemAsync(1, 0);

        Assert.False(result.Succeeded);
        Assert.Empty(service.GetCart().Items);
    }

    // TC-14
    [Fact]
    public async Task RemoveItem_RemovesTheLineAndTotalsUpdate()
    {
        GivenProduct(id: 1, price: 1000m);
        GivenProduct(id: 2, name: "Phone", price: 500m);
        var service = CreateService();
        await service.AddItemAsync(1, 2);
        await service.AddItemAsync(2, 1);

        service.RemoveItem(1);

        var cart = service.GetCart();
        Assert.Equal(2, Assert.Single(cart.Items).ProductId);
        Assert.Equal(500m, service.CalculateTotals().Total);
    }

    // TC-15
    [Fact]
    public async Task Cart_SurvivesNavigation_AnotherServiceInstanceSeesTheSameItems()
    {
        GivenProduct();
        await CreateService().AddItemAsync(1, 2);   // first request

        var nextRequest = CreateService();           // new service, same session storage

        Assert.Equal(2, nextRequest.GetItemCount());
    }

    // TC-16
    [Fact]
    public async Task CalculateTotals_MatchesAManualCalculation()
    {
        GivenProduct(id: 1, price: 1000m);
        GivenProduct(id: 2, name: "Phone", price: 500m);
        var service = CreateService();
        await service.AddItemAsync(1, 2);   // 2000
        await service.AddItemAsync(2, 1);   //  500

        var totals = service.CalculateTotals();

        Assert.Equal(3, totals.ItemCount);
        Assert.Equal(2500m, totals.Subtotal);
        Assert.Equal(0m, totals.Discount);
        Assert.Equal(2500m, totals.Total);
    }

    // TC-16 (discount rule: 10% from a subtotal of 50,000)
    public static IEnumerable<object[]> DiscountCases => new[]
    {
        new object[] { 49999.99m, 0m },
        new object[] { 50000m, 5000m },
        new object[] { 80000m, 8000m }
    };

    [Theory]
    [MemberData(nameof(DiscountCases))]
    public void CalculateTotals_AppliesTheDiscountOnlyFromTheThreshold(decimal subtotal, decimal expectedDiscount)
    {
        var service = CreateService();
        var cart = new Cart
        {
            Items = { new CartItem { ProductId = 1, UnitPrice = subtotal, Quantity = 1 } }
        };

        var totals = service.CalculateTotals(cart);

        Assert.Equal(subtotal, totals.Subtotal);
        Assert.Equal(expectedDiscount, totals.Discount);
        Assert.Equal(subtotal - expectedDiscount, totals.Total);
    }

    [Fact]
    public async Task UpdateQuantity_AboveStock_FailsAndKeepsTheOldQuantity()
    {
        GivenProduct(stock: 3);
        var service = CreateService();
        await service.AddItemAsync(1, 1);

        var result = await service.UpdateQuantityAsync(1, 10);

        Assert.False(result.Succeeded);
        Assert.Equal(1, Assert.Single(service.GetCart().Items).Quantity);
    }

    [Fact]
    public async Task UpdateQuantity_ToZero_RemovesTheLine()
    {
        GivenProduct();
        var service = CreateService();
        await service.AddItemAsync(1, 2);

        var result = await service.UpdateQuantityAsync(1, 0);

        Assert.True(result.Succeeded);
        Assert.Empty(service.GetCart().Items);
    }
}
