using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Data.Repositories;
using TechXpress.Services.Interfaces;
using TechXpress.Web.Models;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Controllers;

public class HomeController : Controller
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;

    public HomeController(IProductService products, ICategoryService categories)
    {
        _products = products;
        _categories = categories;
    }

    public async Task<IActionResult> Index()
    {
        var categories = (await _categories.GetAllAsync()).ToList();

        // The 8 newest products (highest id first)
        var newest = await _products.GetTableAsync(new TableQuery(null, 0, 8, "id", true));

        return View(new HomeViewModel
        {
            Categories = categories,
            NewArrivals = newest.Items
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
