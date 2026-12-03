using TechXpress.Services.Common;

namespace TechXpress.Services.Interfaces;

public interface IPaymentService
{
    // Creates the Stripe Checkout Session and returns its URL.
    // successUrl must contain the text {CHECKOUT_SESSION_ID}.
    Task<ServiceResult<string>> CreatePaymentAsync(
        int orderId, string userId, string successUrl, string cancelUrl);

    // Checks the session with Stripe. Only a paid session with the right order and amount
    // saves a Payment row and marks the order as Paid.
    Task<ServiceResult> ConfirmPaymentAsync(int orderId, string userId, string sessionId);
}
