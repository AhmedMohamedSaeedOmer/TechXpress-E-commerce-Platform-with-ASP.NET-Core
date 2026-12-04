using TechXpress.Data.Entities;

namespace TechXpress.Web.ViewModels;

public class DashboardViewModel
{
    public int TotalOrders { get; init; }
    public int PendingOrders { get; init; }
    public decimal Revenue { get; init; }
    public int ProductCount { get; init; }
    public int CategoryCount { get; init; }

    public IReadOnlyList<Order> RecentOrders { get; init; } = Array.Empty<Order>();
    public IReadOnlyList<Product> LowStock { get; init; } = Array.Empty<Product>();
    public IReadOnlyDictionary<string, int> StatusCounts { get; init; } = new Dictionary<string, int>();
}
