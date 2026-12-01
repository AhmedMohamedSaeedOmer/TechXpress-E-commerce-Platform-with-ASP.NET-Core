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
}
