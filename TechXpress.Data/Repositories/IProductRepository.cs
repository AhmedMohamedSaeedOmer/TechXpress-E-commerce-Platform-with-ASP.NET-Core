using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetWithCategoryAsync(int id);

    Task<(IEnumerable<Product> Items, int Total)> SearchAsync(
        string? term, int? categoryId, int page, int pageSize);

    
    Task<bool> HasOrdersAsync(int productId);
}
