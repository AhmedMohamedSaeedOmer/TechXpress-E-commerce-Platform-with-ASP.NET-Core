using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;

namespace TechXpress.Services.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<Category>> GetAllAsync();
    Task<TableResult<CategoryRow>> GetTableAsync(TableQuery query);
    Task<Category?> GetByIdAsync(int id);

    Task<ServiceResult<Category>> CreateAsync(Category category);
    Task<ServiceResult> UpdateAsync(Category category);
    Task<ServiceResult> DeleteAsync(int id);
}
