using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<bool> HasProductsAsync(int categoryId);
    Task<TableResult<CategoryRow>> GetTableAsync(TableQuery query);
}
