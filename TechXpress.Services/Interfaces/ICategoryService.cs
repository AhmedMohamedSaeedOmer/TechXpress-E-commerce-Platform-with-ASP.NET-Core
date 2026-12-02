using TechXpress.Data.Entities;
using TechXpress.Services.Common;

namespace TechXpress.Services.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);

    Task<ServiceResult<Category>> CreateAsync(Category category);
    Task<ServiceResult> UpdateAsync(Category category);
    Task<ServiceResult> DeleteAsync(int id);
}
