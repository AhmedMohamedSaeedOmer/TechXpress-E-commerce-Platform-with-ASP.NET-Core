using Stripe;
using Stripe.Checkout;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services.Implementations;

public class StripeGateway : IStripeGateway
{
    private readonly StripeSettings _settings;

    public StripeGateway(StripeSettings settings) => _settings = settings;

    private SessionService CreateSessionService()
    {
        var key = _settings.SecretKey?.Trim();

        if (string.IsNullOrWhiteSpace(key))
            throw new PaymentGatewayException(
                "Stripe is not configured. Set Stripe:SecretKey in user secrets.");

        if (!key.StartsWith("sk_") && !key.StartsWith("rk_"))
            throw new PaymentGatewayException(
                "Stripe:SecretKey is not a secret key. It must start with sk_test_ or sk_live_.");

        try
        {
            return new SessionService(new StripeClient(key));
        }
        catch (ArgumentException ex)
        {
            throw new PaymentGatewayException(
                "The Stripe secret key is not valid. Check it for spaces or extra text.", ex);
        }
    }

    public async Task<StripeSessionInfo> CreateCheckoutSessionAsync(CheckoutSessionRequest request)
    {
        var service = CreateSessionService();

        var options = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            ClientReferenceId = request.OrderId.ToString(),
            LineItems = request.Lines.Select(l => new SessionLineItemOptions
            {
                Quantity = l.Quantity,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = request.Currency,
                    UnitAmount = l.UnitAmountMinor,
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = l.Name
                    }
                }
            }).ToList()
        };

        try
        {
            var session = await service.CreateAsync(options);
            return Map(session);
        }
        catch (StripeException ex)
        {
            throw new PaymentGatewayException("Stripe could not create the payment session.", ex);
        }
    }

    public async Task<StripeSessionInfo?> GetSessionAsync(string sessionId)
    {
        var service = CreateSessionService();

        try
        {
            var session = await service.GetAsync(sessionId);
            return session is null ? null : Map(session);
        }
        catch (StripeException ex)
        {
            throw new PaymentGatewayException("Stripe could not retrieve the payment session.", ex);
        }
    }

    private static StripeSessionInfo Map(Session s) => new(
        s.Id, s.Url, s.PaymentStatus, s.AmountTotal, s.Currency, s.PaymentIntentId, s.ClientReferenceId);
}
