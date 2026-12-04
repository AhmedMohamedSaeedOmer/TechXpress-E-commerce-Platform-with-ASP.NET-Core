using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Interfaces;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly IOrderService _orders;

    public DashboardController(IProductService products, ICategoryService categories, IOrderService orders)
    {
        _products = products;
        _categories = categories;
        _orders = orders;
    }

    // GET /Admin
    public async Task<IActionResult> Index()
    {
        // Fine for a small store. A big store would count in the database instead.
        var orders = (await _orders.GetAllOrdersAsync()).ToList();

        var productTable = await _products.GetTableAsync(new TableQuery(null, 0, 5, "stockquantity", false));
        var categoryTable = await _categories.GetTableAsync(new TableQuery(null, 0, 1));

        var earning = new[] { OrderStatus.Paid, OrderStatus.Shipped, OrderStatus.Delivered };

        return View(new DashboardViewModel
        {
            TotalOrders = orders.Count,
            PendingOrders = orders.Count(o => o.Status == OrderStatus.Pending),
            Revenue = orders.Where(o => earning.Contains(o.Status)).Sum(o => o.TotalAmount),
            ProductCount = productTable.Total,
            CategoryCount = categoryTable.Total,
            RecentOrders = orders.Take(5).ToList(),     // already newest first
            LowStock = productTable.Items,              // the 5 products with the least stock
            StatusCounts = orders.GroupBy(o => o.Status).ToDictionary(g => g.Key, g => g.Count())
        });
    }
}
