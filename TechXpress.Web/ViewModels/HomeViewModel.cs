using TechXpress.Data.Entities;

namespace TechXpress.Web.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Category> Categories { get; init; } = Array.Empty<Category>();
    public IReadOnlyList<Product> NewArrivals { get; init; } = Array.Empty<Product>();
}
