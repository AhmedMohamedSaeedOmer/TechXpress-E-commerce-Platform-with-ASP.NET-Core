using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Product?> GetWithCategoryAsync(int id) =>
        await _set.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<(IEnumerable<Product> Items, int Total)> SearchAsync(
        string? term, int? categoryId, int page, int pageSize)
    {
        var query = _set.AsNoTracking().Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
        {
            term = term.Trim();
            query = query.Where(p => p.Name.Contains(term) ||
                                     (p.Description != null && p.Description.Contains(term)));
        }

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<bool> HasOrdersAsync(int productId) =>
        await _db.OrderDetails.AnyAsync(d => d.ProductId == productId);
}
