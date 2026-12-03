using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TechXpress.Data.Entities;
using TechXpress.Services.Interfaces;
using TechXpress.Web.Infrastructure;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private readonly IProductService _products;
    private readonly ICategoryService _categories;
    private readonly ProductImageStorage _images;

    public ProductsController(IProductService products, ICategoryService categories, ProductImageStorage images)
    {
        _products = products;
        _categories = categories;
        _images = images;
    }

    // GET /Admin/Products
    public IActionResult Index() => View();

    // GET /Admin/Products/GetAll  (server-side DataTables)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var (draw, query) = DataTablesRequest.Parse(Request);
        var result = await _products.GetTableAsync(query);

        return Json(new
        {
            draw,
            recordsTotal = result.Total,
            recordsFiltered = result.Filtered,
            data = result.Items.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                category = p.Category.Name,
                price = p.Price,
                stockQuantity = p.StockQuantity
            })
        });
    }

    // GET /Admin/Products/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel();
        await FillCategoriesAsync(model);
        return View(model);
    }

    // POST /Admin/Products/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
            return await RedisplayAsync(model);

        string? imageUrl = null;
        if (model.ImageFile is { Length: > 0 })
        {
            var saved = await _images.SaveAsync(model.ImageFile);
            if (!saved.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), saved.Error!);
                return await RedisplayAsync(model);
            }
            imageUrl = saved.Value;
        }

        var result = await _products.CreateAsync(new Product
        {
            Name = model.Name,
            Description = model.Description,
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            CategoryId = model.CategoryId,
            ImageUrl = imageUrl
        });

        if (!result.Succeeded)
        {
            _images.Delete(imageUrl);   // do not leave an unused file behind
            ModelState.AddModelError(string.Empty, result.Error!);
            return await RedisplayAsync(model);
        }

        TempData["Success"] = "The product was created.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Products/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null) return NotFound();

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            ExistingImageUrl = product.ImageUrl
        };

        await FillCategoriesAsync(model);
        return View(model);
    }

    // POST /Admin/Products/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var existing = await _products.GetByIdAsync(id);
        if (existing is null) return NotFound();

        // Never trust the hidden field: the stored value is the truth.
        model.ExistingImageUrl = existing.ImageUrl;

        if (!ModelState.IsValid)
            return await RedisplayAsync(model);

        var oldImageUrl = existing.ImageUrl;
        var imageUrl = oldImageUrl;
        string? newImageUrl = null;

        if (model.ImageFile is { Length: > 0 })
        {
            var saved = await _images.SaveAsync(model.ImageFile);
            if (!saved.Succeeded)
            {
                ModelState.AddModelError(nameof(model.ImageFile), saved.Error!);
                return await RedisplayAsync(model);
            }
            newImageUrl = saved.Value;
            imageUrl = newImageUrl;
        }

        var result = await _products.UpdateAsync(new Product
        {
            Id = id,
            Name = model.Name,
            Description = model.Description,
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            CategoryId = model.CategoryId,
            ImageUrl = imageUrl
        });

        if (!result.Succeeded)
        {
            _images.Delete(newImageUrl);
            ModelState.AddModelError(string.Empty, result.Error!);
            return await RedisplayAsync(model);
        }

        if (newImageUrl is not null)
            _images.Delete(oldImageUrl);   // the old picture is no longer used

        TempData["Success"] = "The product was updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Admin/Products/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null)
            return Json(new { success = false, message = "Product not found." });

        var imageUrl = product.ImageUrl;
        var result = await _products.DeleteAsync(id);

        if (result.Succeeded)
            _images.Delete(imageUrl);

        return Json(new
        {
            success = result.Succeeded,
            message = result.Succeeded ? "The product was deleted." : result.Error
        });
    }

    private async Task FillCategoriesAsync(ProductFormViewModel model)
    {
        var categories = await _categories.GetAllAsync();
        model.Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString()));
    }

    private async Task<IActionResult> RedisplayAsync(ProductFormViewModel model)
    {
        await FillCategoriesAsync(model);
        return View(model.Id == 0 ? "Create" : "Edit", model);
    }
}
