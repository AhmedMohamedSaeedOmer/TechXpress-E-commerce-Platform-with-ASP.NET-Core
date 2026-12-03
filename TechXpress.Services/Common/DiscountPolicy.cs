namespace TechXpress.Services.Common;

// One place for the discount rule, used by the cart (display) and the order (saved total).
public static class DiscountPolicy
{
    public const decimal ThresholdAmount = 50000m;  // subtotal needed for the discount
    public const decimal Rate = 0.10m;              // 10%

    public static decimal GetDiscount(decimal subtotal) =>
        subtotal >= ThresholdAmount
            ? Math.Round(subtotal * Rate, 2, MidpointRounding.AwayFromZero)
            : 0m;
}
