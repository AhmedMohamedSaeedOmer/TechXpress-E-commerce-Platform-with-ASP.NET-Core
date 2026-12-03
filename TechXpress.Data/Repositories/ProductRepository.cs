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
        string? term, int? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize)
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

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<TableResult<Product>> GetTableAsync(TableQuery q)
    {
        var total = await _set.CountAsync();

        var query = _set.AsNoTracking().Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(p => p.Name.Contains(term) ||
                                     p.Category.Name.Contains(term) ||
                                     (p.Description != null && p.Description.Contains(term)));
        }

        var filtered = await query.CountAsync();

        // Only these column names are accepted (never trust the browser for ORDER BY).
        IOrderedQueryable<Product> ordered = (q.SortColumn.ToLowerInvariant(), q.Descending) switch
        {
            ("name", false) => query.OrderBy(p => p.Name),
            ("name", true) => query.OrderByDescending(p => p.Name),
            ("category", false) => query.OrderBy(p => p.Category.Name),
            ("category", true) => query.OrderByDescending(p => p.Category.Name),
            ("price", false) => query.OrderBy(p => p.Price),
            ("price", true) => query.OrderByDescending(p => p.Price),
            ("stockquantity", false) => query.OrderBy(p => p.StockQuantity),
            ("stockquantity", true) => query.OrderByDescending(p => p.StockQuantity),
            (_, true) => query.OrderByDescending(p => p.Id),
            _ => query.OrderBy(p => p.Id)
        };

        var items = await ordered.Skip(q.Start).Take(q.Length).ToListAsync();
        return new TableResult<Product>(items, total, filtered);
    }

    public async Task<bool> HasOrdersAsync(int productId) =>
        await _db.OrderDetails.AnyAsync(d => d.ProductId == productId);
}
