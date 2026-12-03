using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Models;

namespace TechXpress.Services.Interfaces;

public interface IOrderService
{
    Task<ServiceResult<Order>> PlaceOrderAsync(
        string userId, string shippingAddress, IReadOnlyCollection<CartItem> items);

    Task<IEnumerable<Order>> GetOrdersByUserAsync(string userId);
    Task<IEnumerable<Order>> GetAllOrdersAsync();
    Task<TableResult<Order>> GetTableAsync(TableQuery query);

    Task<Order?> GetByIdAsync(int id);
    // Returns null if the order does not exist or belongs to another user.
    Task<Order?> GetOrderForUserAsync(int id, string userId);

    Task<ServiceResult> MarkAsPaidAsync(int orderId);
    // userId = null means an admin cancels; otherwise the order must belong to that user.
    Task<ServiceResult> CancelOrderAsync(int orderId, string? userId = null);
    Task<ServiceResult> UpdateStatusAsync(int orderId, string newStatus);
}
