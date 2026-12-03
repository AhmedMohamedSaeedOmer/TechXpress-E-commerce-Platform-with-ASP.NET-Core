using TechXpress.Data.Entities;

namespace TechXpress.Data.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetWithDetailsAsync(int id);
    Task<IEnumerable<Order>> GetByUserAsync(string userId);
    Task<IEnumerable<Order>> GetAllWithUsersAsync();
    Task<TableResult<Order>> GetTableAsync(TableQuery query);
}
