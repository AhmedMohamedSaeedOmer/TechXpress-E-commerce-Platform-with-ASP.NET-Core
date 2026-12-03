using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Services.Interfaces;
using TechXpress.Web.Infrastructure;

namespace TechXpress.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    // GET /Admin/Orders
    public IActionResult Index() => View();

    // GET /Admin/Orders/GetAll  (server-side DataTables)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var (draw, query) = DataTablesRequest.Parse(Request);
        var result = await _orders.GetTableAsync(query);

        return Json(new
        {
            draw,
            recordsTotal = result.Total,
            recordsFiltered = result.Filtered,
            data = result.Items.Select(o => new
            {
                id = o.Id,
                customer = $"{o.User.FullName} ({o.User.Email})",
                // Marked as UTC so the browser shows the customer's local time.
                orderDate = DateTime.SpecifyKind(o.OrderDate, DateTimeKind.Utc),
                total = o.TotalAmount,
                status = o.Status
            })
        });
    }

    // GET /Admin/Orders/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orders.GetByIdAsync(id);
        if (order is null) return NotFound();

        return View(order);
    }

    // POST /Admin/Orders/UpdateStatus
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var result = await _orders.UpdateStatusAsync(id, status);

        return Json(new
        {
            success = result.Succeeded,
            message = result.Succeeded ? $"The order is now {status}." : result.Error
        });
    }
}
