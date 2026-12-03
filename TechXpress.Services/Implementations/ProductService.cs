using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;

namespace TechXpress.Services.Implementations;

public class ProductService : IProductService
{
    private const int MaxPageSize = 50;
    private readonly IUnitOfWork _uow;

    public ProductService(IUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<Product>> GetProductsAsync(
        string? term = null, int? categoryId = null,
        decimal? minPrice = null, decimal? maxPrice = null,
        int page = 1, int pageSize = 9)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 9;
        if (pageSize > MaxPageSize) pageSize = MaxPageSize;

        // The customer typed the range backwards: fix it instead of showing nothing.
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            (minPrice, maxPrice) = (maxPrice, minPrice);

        var (items, total) = await _uow.Products.SearchAsync(
            term, categoryId, minPrice, maxPrice, page, pageSize);

        return new PagedResult<Product>
        {
            Items = items.ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public Task<TableResult<Product>> GetTableAsync(TableQuery query) =>
        _uow.Products.GetTableAsync(query.Normalize());

    public Task<Product?> GetByIdAsync(int id) => _uow.Products.GetWithCategoryAsync(id);

    public async Task<ServiceResult<Product>> CreateAsync(Product product)
    {
        var error = await ValidateAsync(product);
        if (error is not null) return ServiceResult<Product>.Fail(error);

        product.Id = 0;
        product.Name = product.Name.Trim();

        await _uow.Products.AddAsync(product);
        await _uow.SaveChangesAsync();

        return ServiceResult<Product>.Ok(product);
    }

    public async Task<ServiceResult> UpdateAsync(Product product)
    {
        var existing = await _uow.Products.GetByIdAsync(product.Id);
        if (existing is null) return ServiceResult.Fail("Product not found.");

        var error = await ValidateAsync(product);
        if (error is not null) return ServiceResult.Fail(error);

        existing.Name = product.Name.Trim();
        existing.Description = product.Description;
        existing.Price = product.Price;
        existing.StockQuantity = product.StockQuantity;
        existing.ImageUrl = product.ImageUrl;
        existing.CategoryId = product.CategoryId;

        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var product = await _uow.Products.GetByIdAsync(id);
        if (product is null) return ServiceResult.Fail("Product not found.");

        if (await _uow.Products.HasOrdersAsync(id))
            return ServiceResult.Fail("This product is part of existing orders and cannot be deleted.");

        _uow.Products.Remove(product);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<string?> ValidateAsync(Product p)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) return "Product name is required.";
        if (p.Name.Trim().Length > 200) return "Product name must be 200 characters or less.";
        if (p.Price < 0) return "Price cannot be negative.";
        if (p.StockQuantity < 0) return "Stock quantity cannot be negative.";

        var category = await _uow.Categories.GetByIdAsync(p.CategoryId);
        if (category is null) return "The selected category does not exist.";

        return null;
    }
}
