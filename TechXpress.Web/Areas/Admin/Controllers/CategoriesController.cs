using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Data.Entities;
using TechXpress.Services.Interfaces;
using TechXpress.Web.Infrastructure;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories) => _categories = categories;

    // GET /Admin/Categories
    public IActionResult Index() => View();

    // GET /Admin/Categories/GetAll  (server-side DataTables)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var (draw, query) = DataTablesRequest.Parse(Request);
        var result = await _categories.GetTableAsync(query);

        return Json(new
        {
            draw,
            recordsTotal = result.Total,
            recordsFiltered = result.Filtered,
            data = result.Items.Select(c => new
            {
                id = c.Id,
                name = c.Name,
                description = c.Description,
                productCount = c.ProductCount
            })
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _categories.CreateAsync(
            new Category { Name = model.Name, Description = model.Description });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Error!);
            return View(model);
        }

        TempData["Success"] = "The category was created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category is null) return NotFound();

        return View(new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var result = await _categories.UpdateAsync(
            new Category { Id = id, Name = model.Name, Description = model.Description });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Name), result.Error!);
            return View(model);
        }

        TempData["Success"] = "The category was updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Admin/Categories/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categories.DeleteAsync(id);

        return Json(new
        {
            success = result.Succeeded,
            message = result.Succeeded ? "The category was deleted." : result.Error
        });
    }
}
