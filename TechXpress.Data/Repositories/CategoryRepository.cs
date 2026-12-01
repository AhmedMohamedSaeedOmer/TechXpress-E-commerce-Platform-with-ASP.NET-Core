using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext db) : base(db) { }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null) =>
        await _set.AnyAsync(c => c.Name == name && (excludeId == null || c.Id != excludeId));

    public async Task<bool> HasProductsAsync(int categoryId) =>
        await _db.Products.AnyAsync(p => p.CategoryId == categoryId);
}
