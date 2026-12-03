namespace TechXpress.Services.Common;

public static class MoneyHelper
{
    // Stripe wants the amount in the smallest unit (cents/piasters).
    public static long ToMinorUnits(decimal amount) =>
        (long)Math.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);
}
