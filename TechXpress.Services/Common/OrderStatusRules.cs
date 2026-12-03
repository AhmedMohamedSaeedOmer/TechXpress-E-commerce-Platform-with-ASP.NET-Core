using TechXpress.Data.Entities;

namespace TechXpress.Services.Common;

// The State Diagram in one place: which status can follow which.
public static class OrderStatusRules
{
    public static readonly IReadOnlyDictionary<string, string[]> Transitions =
        new Dictionary<string, string[]>
        {
            [OrderStatus.Pending]   = new[] { OrderStatus.Paid, OrderStatus.Cancelled },
            [OrderStatus.Paid]      = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
            [OrderStatus.Shipped]   = new[] { OrderStatus.Delivered },
            [OrderStatus.Delivered] = Array.Empty<string>(),
            [OrderStatus.Cancelled] = Array.Empty<string>()
        };

    public static IReadOnlyList<string> NextStatuses(string current) =>
        Transitions.TryGetValue(current, out var next) ? next : Array.Empty<string>();
}
