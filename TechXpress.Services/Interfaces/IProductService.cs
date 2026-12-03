using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;

namespace TechXpress.Services.Interfaces;

public interface IProductService
{
    Task<PagedResult<Product>> GetProductsAsync(
        string? term = null, int? categoryId = null,
        decimal? minPrice = null, decimal? maxPrice = null,
        int page = 1, int pageSize = 9);

    Task<TableResult<Product>> GetTableAsync(TableQuery query);

    Task<Product?> GetByIdAsync(int id);

    Task<ServiceResult<Product>> CreateAsync(Product product);
    Task<ServiceResult> UpdateAsync(Product product);
    Task<ServiceResult> DeleteAsync(int id);
}
