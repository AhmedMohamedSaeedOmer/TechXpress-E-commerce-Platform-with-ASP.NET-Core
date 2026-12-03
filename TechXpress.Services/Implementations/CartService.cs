using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services.Implementations;

public class CartService : ICartService
{
    private readonly ICartStorage _storage;
    private readonly IUnitOfWork _uow;

    public CartService(ICartStorage storage, IUnitOfWork uow)
    {
        _storage = storage;
        _uow = uow;
    }

    public Cart GetCart() => _storage.Load();

    public int GetItemCount() => GetCart().Items.Sum(i => i.Quantity);

    public async Task<ServiceResult> AddItemAsync(int productId, int quantity = 1)
    {
        if (quantity < 1) return ServiceResult.Fail("Quantity must be at least 1.");

        var product = await _uow.Products.GetByIdAsync(productId);
        if (product is null) return ServiceResult.Fail("Product not found.");
        if (product.StockQuantity <= 0) return ServiceResult.Fail("This product is out of stock");

        var cart = _storage.Load();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;

        if (newQuantity > product.StockQuantity)
            return ServiceResult.Fail($"Only {product.StockQuantity} unit(s) available.");

        if (item is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = newQuantity
            });
        }
        else
        {
            item.Quantity = newQuantity;
            item.UnitPrice = product.Price;
            item.Name = product.Name;
        }

        _storage.Save(cart);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateQuantityAsync(int productId, int quantity)
    {
        var cart = _storage.Load();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null) return ServiceResult.Fail("This product is not in your cart.");

        if (quantity <= 0)
        {
            cart.Items.Remove(item);
            _storage.Save(cart);
            return ServiceResult.Ok();
        }

        var product = await _uow.Products.GetByIdAsync(productId);
        if (product is null) return ServiceResult.Fail("Product not found.");
        if (quantity > product.StockQuantity)
            return ServiceResult.Fail($"Only {product.StockQuantity} unit(s) available.");

        item.Quantity = quantity;
        item.UnitPrice = product.Price;
        _storage.Save(cart);
        return ServiceResult.Ok();
    }

    public void RemoveItem(int productId)
    {
        var cart = _storage.Load();
        if (cart.Items.RemoveAll(i => i.ProductId == productId) > 0)
            _storage.Save(cart);
    }

    public void Clear() => _storage.Save(new Cart());

    public CartTotals CalculateTotals() => CalculateTotals(_storage.Load());

    public CartTotals CalculateTotals(Cart cart)
    {
        var subtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
        var discount = DiscountPolicy.GetDiscount(subtotal);

        return new CartTotals
        {
            ItemCount = cart.Items.Sum(i => i.Quantity),
            Subtotal = subtotal,
            Discount = discount,
            Total = subtotal - discount
        };
    }
}
