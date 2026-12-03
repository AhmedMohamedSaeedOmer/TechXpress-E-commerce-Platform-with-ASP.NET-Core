using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Order?> GetWithDetailsAsync(int id) =>
        await _set
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .Include(o => o.Payments)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IEnumerable<Order>> GetByUserAsync(string userId) =>
        await _set.AsNoTracking()
            .Include(o => o.OrderDetails).ThenInclude(d => d.Product)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task<IEnumerable<Order>> GetAllWithUsersAsync() =>
        await _set.AsNoTracking()
            .Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task<TableResult<Order>> GetTableAsync(TableQuery q)
    {
        var total = await _set.CountAsync();

        var query = _set.AsNoTracking().Include(o => o.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            query = query.Where(o => o.Id.ToString().Contains(term) ||
                                     o.Status.Contains(term) ||
                                     o.User.FullName.Contains(term) ||
                                     (o.User.Email != null && o.User.Email.Contains(term)));
        }

        var filtered = await query.CountAsync();

        IOrderedQueryable<Order> ordered = (q.SortColumn.ToLowerInvariant(), q.Descending) switch
        {
            ("customer", false) => query.OrderBy(o => o.User.FullName),
            ("customer", true) => query.OrderByDescending(o => o.User.FullName),
            ("orderdate", false) => query.OrderBy(o => o.OrderDate),
            ("orderdate", true) => query.OrderByDescending(o => o.OrderDate),
            ("total", false) => query.OrderBy(o => o.TotalAmount),
            ("total", true) => query.OrderByDescending(o => o.TotalAmount),
            ("status", false) => query.OrderBy(o => o.Status),
            ("status", true) => query.OrderByDescending(o => o.Status),
            ("id", false) => query.OrderBy(o => o.Id),
            ("id", true) => query.OrderByDescending(o => o.Id),
            _ => query.OrderByDescending(o => o.OrderDate)   // newest first by default
        };

        var items = await ordered.Skip(q.Start).Take(q.Length).ToListAsync();
        return new TableResult<Order>(items, total, filtered);
    }
}
