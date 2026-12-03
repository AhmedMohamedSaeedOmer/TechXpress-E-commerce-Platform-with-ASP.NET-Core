using TechXpress.Data.Entities;
using TechXpress.Services.Common;

namespace TechXpress.Web.ViewModels;

public class ProductListViewModel
{
    public PagedResult<Product> Result { get; init; } = new();
    public IEnumerable<Category> Categories { get; init; } = Array.Empty<Category>();

    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
}
