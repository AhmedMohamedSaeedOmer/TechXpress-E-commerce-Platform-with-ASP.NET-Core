using Microsoft.AspNetCore.Mvc;
using TechXpress.Services.Interfaces;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Controllers;

public class ProductsController : Controller
{
    private const int PageSize = 9;

    private readonly IProductService _products;
    private readonly ICategoryService _categories;

    public ProductsController(IProductService products, ICategoryService categories)
    {
        _products = products;
        _categories = categories;
    }

    // GET /Products?search=&categoryId=&minPrice=&maxPrice=&page=
    public async Task<IActionResult> Index(
        string? search, int? categoryId, decimal? minPrice, decimal? maxPrice, int page = 1)
    {
        var result = await _products.GetProductsAsync(search, categoryId, minPrice, maxPrice, page, PageSize);

        return View(new ProductListViewModel
        {
            Result = result,
            Categories = await _categories.GetAllAsync(),
            Search = search,
            CategoryId = categoryId,
            MinPrice = minPrice,
            MaxPrice = maxPrice
        });
    }

    // GET /Products/Search  (live search, called with jQuery)
    [HttpGet]
    public async Task<IActionResult> Search(
        string? search, int? categoryId, decimal? minPrice, decimal? maxPrice)
    {
        var result = await _products.GetProductsAsync(search, categoryId, minPrice, maxPrice, 1, 8);

        return Json(new
        {
            success = true,
            data = result.Items.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                price = p.Price,
                imageUrl = p.ImageUrl,
                stockQuantity = p.StockQuantity
            })
        });
    }

    // GET /Products/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null) return NotFound();

        return View(product);
    }
}
