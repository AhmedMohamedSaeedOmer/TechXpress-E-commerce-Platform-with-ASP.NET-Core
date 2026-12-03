using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;

namespace TechXpress.Services.Implementations;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;

    public CategoryService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<Category>> GetAllAsync() =>
        (await _uow.Categories.GetAllAsync()).OrderBy(c => c.Name).ToList();

    public Task<TableResult<CategoryRow>> GetTableAsync(TableQuery query) =>
        _uow.Categories.GetTableAsync(query.Normalize());

    public Task<Category?> GetByIdAsync(int id) => _uow.Categories.GetByIdAsync(id);

    public async Task<ServiceResult<Category>> CreateAsync(Category category)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
            return ServiceResult<Category>.Fail("Category name is required.");

        category.Name = category.Name.Trim();
        if (category.Name.Length > 100)
            return ServiceResult<Category>.Fail("Category name must be 100 characters or less.");

        if (await _uow.Categories.NameExistsAsync(category.Name))
            return ServiceResult<Category>.Fail("A category with this name already exists.");

        category.Id = 0;
        await _uow.Categories.AddAsync(category);
        await _uow.SaveChangesAsync();

        return ServiceResult<Category>.Ok(category);
    }

    public async Task<ServiceResult> UpdateAsync(Category category)
    {
        var existing = await _uow.Categories.GetByIdAsync(category.Id);
        if (existing is null) return ServiceResult.Fail("Category not found.");

        if (string.IsNullOrWhiteSpace(category.Name))
            return ServiceResult.Fail("Category name is required.");

        var name = category.Name.Trim();
        if (name.Length > 100)
            return ServiceResult.Fail("Category name must be 100 characters or less.");

        if (await _uow.Categories.NameExistsAsync(name, category.Id))
            return ServiceResult.Fail("A category with this name already exists.");

        existing.Name = name;
        existing.Description = category.Description;

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _uow.Categories.GetByIdAsync(id);
        if (category is null) return ServiceResult.Fail("Category not found.");

        if (await _uow.Categories.HasProductsAsync(id))
            return ServiceResult.Fail("This category still has products. Move or delete them first.");

        _uow.Categories.Remove(category);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
