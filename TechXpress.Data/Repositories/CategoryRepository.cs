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

        var query = _set.AsNoTracking()
            .Select(c => new CategoryRow(c.Id, c.Name, c.Description, c.Products.Count));

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(r => r.Name.Contains(term) ||
                                     (r.Description != null && r.Description.Contains(term)));
        }

        var filtered = await query.CountAsync();

        IOrderedQueryable<CategoryRow> ordered = (q.SortColumn.ToLowerInvariant(), q.Descending) switch
        {
            ("name", false) => query.OrderBy(r => r.Name),
            ("name", true) => query.OrderByDescending(r => r.Name),
            ("description", false) => query.OrderBy(r => r.Description),
            ("description", true) => query.OrderByDescending(r => r.Description),
            ("productcount", false) => query.OrderBy(r => r.ProductCount),
            ("productcount", true) => query.OrderByDescending(r => r.ProductCount),
            (_, true) => query.OrderByDescending(r => r.Id),
            _ => query.OrderBy(r => r.Id)
        };

        var items = await ordered.Skip(q.Start).Take(q.Length).ToListAsync();
        return new TableResult<CategoryRow>(items, total, filtered);
    }
}
