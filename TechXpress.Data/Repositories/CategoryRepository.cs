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

    public async Task<TableResult<CategoryRow>> GetTableAsync(TableQuery q)
    {
        var total = await _set.CountAsync();

        var query = _set.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(c => c.Name.Contains(term) ||
                                     (c.Description != null && c.Description.Contains(term)));
        }

        var filtered = await query.CountAsync();

        IOrderedQueryable<Category> ordered = (q.SortColumn.ToLowerInvariant(), q.Descending) switch
        {
            ("name", false) => query.OrderBy(c => c.Name),
            ("name", true) => query.OrderByDescending(c => c.Name),
            ("description", false) => query.OrderBy(c => c.Description),
            ("description", true) => query.OrderByDescending(c => c.Description),
            ("productcount", false) => query.OrderBy(c => c.Products.Count),
            ("productcount", true) => query.OrderByDescending(c => c.Products.Count),
            (_, true) => query.OrderByDescending(c => c.Id),
            _ => query.OrderBy(c => c.Id)
        };

        var items = await ordered
            .Skip(q.Start)
            .Take(q.Length)
            .Select(c => new CategoryRow(c.Id, c.Name, c.Description, c.Products.Count))
            .ToListAsync();

        return new TableResult<CategoryRow>(items, total, filtered);
    }
}
