using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services.Implementations;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _uow;

    public OrderService(IUnitOfWork uow) => _uow = uow;

    public async Task<ServiceResult<Order>> PlaceOrderAsync(
        string userId, string shippingAddress, IReadOnlyCollection<CartItem> items)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return ServiceResult<Order>.Fail("You must be logged in to place an order.");

        if (string.IsNullOrWhiteSpace(shippingAddress))
            return ServiceResult<Order>.Fail("Shipping address is required.");

        shippingAddress = shippingAddress.Trim();
        if (shippingAddress.Length > 500)
            return ServiceResult<Order>.Fail("Shipping address must be 500 characters or less.");

        if (items is null || items.Count == 0)
            return ServiceResult<Order>.Fail("Your cart is empty.");

        // Only product ids and quantities are trusted. Prices are read again from the database.
        var lines = items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (lines.Any(l => l.Quantity < 1))
            return ServiceResult<Order>.Fail("Invalid quantity in the cart.");

        await _uow.BeginTransactionAsync();
        try
        {
            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                ShippingAddress = shippingAddress
            };

            decimal subtotal = 0m;

            foreach (var line in lines)
            {
                var product = await _uow.Products.GetByIdAsync(line.ProductId);
                if (product is null)
                {
                    await _uow.RollbackAsync();
                    return ServiceResult<Order>.Fail("A product in your cart no longer exists.");
                }

                if (product.StockQuantity < line.Quantity)
                {
                    await _uow.RollbackAsync();
                    return ServiceResult<Order>.Fail(
                        $"Not enough stock for {product.Name}. Available: {product.StockQuantity}.");
                }

                product.StockQuantity -= line.Quantity;

                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = product.Id,
                    Quantity = line.Quantity,
                    UnitPrice = product.Price   // price snapshot
                });

                subtotal += product.Price * line.Quantity;
            }

            order.TotalAmount = subtotal - DiscountPolicy.GetDiscount(subtotal);

            await _uow.Orders.AddAsync(order);
            await _uow.CommitAsync();   // order + stock change saved together (FR14)

            return ServiceResult<Order>.Ok(order);
        }
        catch (DbUpdateException)
        {
            // Includes the case where two customers buy the last unit at the same time:
            // the CHECK (StockQuantity >= 0) constraint rejects the second one.
            await _uow.RollbackAsync();
            return ServiceResult<Order>.Fail("We could not place your order. Please try again.");
        }
    }

    public Task<IEnumerable<Order>> GetOrdersByUserAsync(string userId) =>
        _uow.Orders.GetByUserAsync(userId);

    public Task<IEnumerable<Order>> GetAllOrdersAsync() =>
        _uow.Orders.GetAllWithUsersAsync();

    public Task<TableResult<Order>> GetTableAsync(TableQuery query) =>
        _uow.Orders.GetTableAsync(query.Normalize());

    public Task<Order?> GetByIdAsync(int id) => _uow.Orders.GetWithDetailsAsync(id);

    public async Task<Order?> GetOrderForUserAsync(int id, string userId)
    {
        var order = await _uow.Orders.GetWithDetailsAsync(id);
        return order is not null && order.UserId == userId ? order : null;
    }

    public async Task<ServiceResult> MarkAsPaidAsync(int orderId)
    {
        var order = await _uow.Orders.GetWithDetailsAsync(orderId);
        if (order is null) return ServiceResult.Fail("Order not found.");

        if (order.Status != OrderStatus.Pending)
            return ServiceResult.Fail($"Only a pending order can be marked as paid. This order is {order.Status}.");

        order.Status = OrderStatus.Paid;
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelOrderAsync(int orderId, string? userId = null)
    {
        var order = await _uow.Orders.GetWithDetailsAsync(orderId);
        if (order is null || (userId is not null && order.UserId != userId))
            return ServiceResult.Fail("Order not found.");

        if (order.Status != OrderStatus.Pending && order.Status != OrderStatus.Paid)
            return ServiceResult.Fail($"An order that is {order.Status} cannot be cancelled.");

        // Put the stock back and change the status in one save.
        foreach (var detail in order.OrderDetails)
            detail.Product.StockQuantity += detail.Quantity;

        order.Status = OrderStatus.Cancelled;
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateStatusAsync(int orderId, string newStatus)
    {
        if (!OrderStatusRules.Transitions.ContainsKey(newStatus ?? string.Empty))
            return ServiceResult.Fail("Invalid status.");

        var order = await _uow.Orders.GetWithDetailsAsync(orderId);
        if (order is null) return ServiceResult.Fail("Order not found.");

        if (order.Status == newStatus)
            return ServiceResult.Fail($"The order is already {newStatus}.");

        if (!OrderStatusRules.Transitions[order.Status].Contains(newStatus!))
            return ServiceResult.Fail($"An order that is {order.Status} cannot change to {newStatus}.");

        if (newStatus == OrderStatus.Cancelled)
            return await CancelOrderAsync(orderId);

        order.Status = newStatus!;
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
