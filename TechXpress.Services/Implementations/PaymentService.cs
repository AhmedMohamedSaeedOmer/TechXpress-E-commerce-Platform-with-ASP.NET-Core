using Microsoft.Extensions.Logging;
using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services.Implementations;

public class PaymentService : IPaymentService
{
    private readonly IUnitOfWork _uow;
    private readonly IStripeGateway _stripe;
    private readonly StripeSettings _settings;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(IUnitOfWork uow, IStripeGateway stripe,
        StripeSettings settings, ILogger<PaymentService> logger)
    {
        _uow = uow;
        _stripe = stripe;
        _settings = settings;
        _logger = logger;
    }

    private string Currency =>
        string.IsNullOrWhiteSpace(_settings.Currency) ? "usd" : _settings.Currency.Trim().ToLowerInvariant();

    public async Task<ServiceResult<string>> CreatePaymentAsync(
        int orderId, string userId, string successUrl, string cancelUrl)
    {
        var order = await _uow.Orders.GetWithDetailsAsync(orderId);
        if (order is null || order.UserId != userId)
            return ServiceResult<string>.Fail("Order not found.");

        if (order.Status != OrderStatus.Pending)
            return ServiceResult<string>.Fail($"This order is {order.Status} and cannot be paid.");

        var request = new CheckoutSessionRequest(
            order.Id, BuildLines(order), Currency, successUrl, cancelUrl);

        try
        {
            var session = await _stripe.CreateCheckoutSessionAsync(request);

            if (string.IsNullOrWhiteSpace(session.Url))
                return ServiceResult<string>.Fail("Could not start the payment. Please try again.");

            return ServiceResult<string>.Ok(session.Url);
        }
        catch (PaymentGatewayException ex)
        {
            _logger.LogError(ex, "Stripe error while creating the payment for order {OrderId}.", orderId);
            return ServiceResult<string>.Fail("The payment service is not available right now. Please try again.");
        }
    }

    public async Task<ServiceResult> ConfirmPaymentAsync(int orderId, string userId, string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return ServiceResult.Fail("Missing payment session.");

        var order = await _uow.Orders.GetWithDetailsAsync(orderId);
        if (order is null || order.UserId != userId)
            return ServiceResult.Fail("Order not found.");

        // The customer refreshed the success page: nothing more to do.
        if (order.Status == OrderStatus.Paid) return ServiceResult.Ok();

        if (order.Status != OrderStatus.Pending)
            return ServiceResult.Fail($"This order is {order.Status} and cannot be paid.");

        StripeSessionInfo? session;
        try
        {
            session = await _stripe.GetSessionAsync(sessionId);
        }
        catch (PaymentGatewayException ex)
        {
            _logger.LogError(ex, "Stripe error while verifying the payment for order {OrderId}.", orderId);
            return ServiceResult.Fail("We could not verify the payment with Stripe. Please try again.");
        }

        if (session is null)
            return ServiceResult.Fail("Payment session not found.");

        if (session.ClientReferenceId != order.Id.ToString())
            return ServiceResult.Fail("This payment does not belong to this order.");

        if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
            return ServiceResult.Fail("The payment was not completed. You can try again.");

        if (session.AmountTotal != MoneyHelper.ToMinorUnits(order.TotalAmount) ||
            !string.Equals(session.Currency, Currency, StringComparison.OrdinalIgnoreCase))
            return ServiceResult.Fail("The paid amount does not match the order total.");

        var stripeId = string.IsNullOrWhiteSpace(session.PaymentIntentId) ? session.Id : session.PaymentIntentId!;

        if (await _uow.Payments.GetByStripeIdAsync(stripeId) is null)
        {
            await _uow.Payments.AddAsync(new Payment
            {
                OrderId = order.Id,
                StripePaymentIntentId = stripeId,
                Amount = order.TotalAmount,
                PaymentStatus = PaymentStatuses.Succeeded,
                CreatedAt = DateTime.UtcNow
            });
        }

        order.Status = OrderStatus.Paid;
        await _uow.SaveChangesAsync();   // payment row and order status saved together

        return ServiceResult.Ok();
    }

    // Stripe's total must equal the order total. Without a discount we send one line per product.
    // With a discount, Stripe cannot take negative lines, so we send one line with the final total.
    private static List<CheckoutLine> BuildLines(Order order)
    {
        var itemsTotal = order.OrderDetails.Sum(d => d.UnitPrice * d.Quantity);

        if (itemsTotal == order.TotalAmount)
        {
            return order.OrderDetails
                .Select(d => new CheckoutLine(d.Product.Name, MoneyHelper.ToMinorUnits(d.UnitPrice), d.Quantity))
                .ToList();
        }

        return new List<CheckoutLine>
        {
            new($"TechXpress order #{order.Id} (discount applied)",
                MoneyHelper.ToMinorUnits(order.TotalAmount), 1)
        };
    }
}
