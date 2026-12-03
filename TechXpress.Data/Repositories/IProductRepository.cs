using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetWithCategoryAsync(int id);

    Task<(IEnumerable<Product> Items, int Total)> SearchAsync(
        string? term, int? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize);

    // Admin DataTable: search, sort and paging done in the database.
    Task<TableResult<Product>> GetTableAsync(TableQuery query);

    // True if the product appears in any order line (it can then no longer be deleted).
    Task<bool> HasOrdersAsync(int productId);
}
