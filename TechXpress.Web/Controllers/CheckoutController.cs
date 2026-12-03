using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Data.Entities;
using TechXpress.Services.Interfaces;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly IPaymentService _payments;
    private readonly IProfileService _profiles;

    public CheckoutController(
        ICartService cart, IOrderService orders, IPaymentService payments, IProfileService profiles)
    {
        _cart = cart;
        _orders = orders;
        _payments = payments;
        _profiles = profiles;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Checkout
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (_cart.GetCart().Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        var profile = await _profiles.GetProfileAsync(UserId);
        return View(BuildViewModel(profile?.Address));
    }

    // POST /Checkout/PlaceOrder
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(PlaceOrderViewModel model)
    {
        var cart = _cart.GetCart();
        if (cart.Items.Count == 0)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        if (!ModelState.IsValid)
            return View("Index", BuildViewModel(model.ShippingAddress));

        // One transaction: check stock, create the Pending order, reduce the stock.
        var placed = await _orders.PlaceOrderAsync(UserId, model.ShippingAddress, cart.Items);
        if (!placed.Succeeded)
        {
            TempData["Error"] = placed.Error;
            return RedirectToAction("Index", "Cart");
        }

        // Then send the customer to Stripe. If Stripe cannot start, the order is cancelled
        // and the stock goes back.
        return await StartPaymentAsync(placed.Value!.Id, cancelOrderOnFailure: true);
    }

    // POST /Checkout/Retry  (pay again for a Pending order)
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Retry(int orderId) =>
        StartPaymentAsync(orderId, cancelOrderOnFailure: false);

    // GET /Checkout/Success?orderId=5&session_id=cs_test_...
    [HttpGet]
    public async Task<IActionResult> Success(int orderId, [FromQuery(Name = "session_id")] string? sessionId)
    {
        // The server asks Stripe. The page itself is never proof of payment.
        var confirmed = await _payments.ConfirmPaymentAsync(orderId, UserId, sessionId ?? string.Empty);
        if (!confirmed.Succeeded)
        {
            return View("PaymentFailed", new PaymentFailedViewModel
            {
                OrderId = orderId,
                Message = confirmed.Error ?? "We could not confirm your payment."
            });
        }

        _cart.Clear();

        var order = await _orders.GetOrderForUserAsync(orderId, UserId);
        if (order is null) return NotFound();

        return View(order);
    }

    // GET /Checkout/Cancel?orderId=5
    [HttpGet]
    public async Task<IActionResult> Cancel(int orderId)
    {
        var order = await _orders.GetOrderForUserAsync(orderId, UserId);
        if (order is null) return NotFound();

        // Never cancel an order that was already paid just because someone opened this URL.
        if (order.Status != OrderStatus.Pending)
        {
            TempData["Error"] = $"This order is {order.Status}, so it was not cancelled.";
            return RedirectToAction("OrderDetails", "Profile", new { id = orderId });
        }

        var result = await _orders.CancelOrderAsync(orderId, UserId);
        if (result.Succeeded)
            TempData["Success"] = "The payment was cancelled. Your order was cancelled and the items went back to stock.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction("Index", "Cart");
    }

    private async Task<IActionResult> StartPaymentAsync(int orderId, bool cancelOrderOnFailure)
    {
        var successUrl = Url.Action(nameof(Success), "Checkout", new { orderId }, Request.Scheme)
                         + "&session_id={CHECKOUT_SESSION_ID}";
        var cancelUrl = Url.Action(nameof(Cancel), "Checkout", new { orderId }, Request.Scheme)!;

        var payment = await _payments.CreatePaymentAsync(orderId, UserId, successUrl, cancelUrl);
        if (payment.Succeeded)
            return Redirect(payment.Value!);

        TempData["Error"] = payment.Error;

        if (cancelOrderOnFailure)
        {
            await _orders.CancelOrderAsync(orderId, UserId);
            return RedirectToAction("Index", "Cart");
        }

        return RedirectToAction("OrderDetails", "Profile", new { id = orderId });
    }

    private CheckoutViewModel BuildViewModel(string? address)
    {
        var cart = _cart.GetCart();
        return new CheckoutViewModel
        {
            Cart = cart,
            Totals = _cart.CalculateTotals(cart),
            ShippingAddress = address ?? string.Empty
        };
    }
}
