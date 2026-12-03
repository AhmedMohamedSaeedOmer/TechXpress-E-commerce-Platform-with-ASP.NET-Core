namespace TechXpress.Services.Interfaces;

public record CheckoutLine(string Name, long UnitAmountMinor, long Quantity);

public record CheckoutSessionRequest(
    int OrderId,
    IReadOnlyList<CheckoutLine> Lines,
    string Currency,
    string SuccessUrl,
    string CancelUrl);

public record StripeSessionInfo(
    string Id,
    string? Url,
    string? PaymentStatus,
    long? AmountTotal,
    string? Currency,
    string? PaymentIntentId,
    string? ClientReferenceId);

public class PaymentGatewayException : Exception
{
    public PaymentGatewayException(string message, Exception? inner = null) : base(message, inner) { }
}

// Thin wrapper around Stripe so PaymentService can be unit tested with a mock (TC-29).
public interface IStripeGateway
{
    Task<StripeSessionInfo> CreateCheckoutSessionAsync(CheckoutSessionRequest request);
    Task<StripeSessionInfo?> GetSessionAsync(string sessionId);
}
