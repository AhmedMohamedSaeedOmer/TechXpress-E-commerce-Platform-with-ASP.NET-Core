using Microsoft.AspNetCore.Mvc;
using TechXpress.Services.Interfaces;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Controllers;

public class CartController : Controller
{
    private readonly ICartService _cart;

    public CartController(ICartService cart) => _cart = cart;

    // GET /Cart
    public IActionResult Index() =>
        View(new CartViewModel { Cart = _cart.GetCart(), Totals = _cart.CalculateTotals() });

    // POST /Cart/Add
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        var result = await _cart.AddItemAsync(productId, quantity);

        if (!result.Succeeded)
            return Json(new { success = false, message = result.Error });

        return Json(new
        {
            success = true,
            message = "Product added to cart",
            data = new { cartCount = _cart.GetItemCount() }
        });
    }

    // POST /Cart/Update
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var result = await _cart.UpdateQuantityAsync(productId, quantity);
        if (!result.Succeeded)
            return Json(new { success = false, message = result.Error });

        var cart = _cart.GetCart();
        var totals = _cart.CalculateTotals(cart);
        var line = cart.Items.FirstOrDefault(i => i.ProductId == productId);

        return Json(new
        {
            success = true,
            message = "Cart updated",
            data = new
            {
                cartCount = totals.ItemCount,
                lineTotal = line?.LineTotal ?? 0m,
                subtotal = totals.Subtotal,
                discount = totals.Discount,
                total = totals.Total
            }
        });
    }

    // POST /Cart/Remove
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        _cart.RemoveItem(productId);
        var totals = _cart.CalculateTotals();

        return Json(new
        {
            success = true,
            message = "Product removed",
            data = new
            {
                cartCount = totals.ItemCount,
                subtotal = totals.Subtotal,
                discount = totals.Discount,
                total = totals.Total
            }
        });
    }

    // POST /Cart/Clear
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        return RedirectToAction(nameof(Index));
    }
}
