namespace TechXpress.Data.Entities;

public static class PaymentStatuses
{
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

public class Payment
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // Card details are never stored, only the Stripe PaymentIntent ID.
    public string StripePaymentIntentId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = PaymentStatuses.Succeeded;
    public DateTime CreatedAt { get; set; }
}
