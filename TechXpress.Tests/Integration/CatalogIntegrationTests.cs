using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Entities;
using TechXpress.Services.Implementations;
using TechXpress.Services.Models;
using TechXpress.Data.Repositories;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Integration;

public class CatalogIntegrationTests : IDisposable
{
    private readonly SqliteDb _db = new();

    public void Dispose() => _db.Dispose();

    // ---------- searching ----------
    // (SQLite compares text with Contains in a case-sensitive way, so these tests use exact case.
    //  SQL Server, used in production, ignores case.)

    // TC-08
    [Fact]
    public async Task Search_ByKeyword_ReturnsOnlyMatchingProducts()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new ProductService(uow).GetProductsAsync(term: "Laptop");

        Assert.Equal(1, result.TotalCount);
        Assert.Equal("Dell Laptop 15", Assert.Single(result.Items).Name);
    }

    // TC-09 (category part. The price range is checked by hand on SQL Server.)
    [Fact]
    public async Task Search_ByCategory_ReturnsOnlyProductsOfThatCategory()
    {
        var seed = await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new ProductService(uow).GetProductsAsync(categoryId: seed.ComputersId);

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, p => Assert.Equal(seed.ComputersId, p.CategoryId));
    }

    // TC-11
    [Fact]
    public async Task Search_NonsenseWord_ReturnsAnEmptyList()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new ProductService(uow).GetProductsAsync(term: "zzzqqq");

        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    // TC-43: the text is sent as a parameter, never glued into the SQL
    [Fact]
    public async Task Search_SqlInjectionText_ReturnsNothingAndDoesNotFail()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new ProductService(uow).GetProductsAsync(term: "' OR 1=1 --");

        Assert.Equal(0, result.TotalCount);
    }

    [Fact]
    public async Task Search_Paging_ReturnsTheRequestedPageAndTheTotal()
    {
        await _db.SeedAsync();   // 3 products
        using var uow = _db.NewUnitOfWork();
        var service = new ProductService(uow);

        var page1 = await service.GetProductsAsync(page: 1, pageSize: 2);
        var page2 = await service.GetProductsAsync(page: 2, pageSize: 2);

        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.Items.Count);
        Assert.Single(page2.Items);
        Assert.Equal(2, page1.TotalPages);
    }

    // ---------- deleting (TC-35, TC-36) ----------

    [Fact]
    public async Task DeleteProduct_ThatIsPartOfAnOrder_IsRefusedAndTheProductStays()
    {
        var seed = await _db.SeedAsync();
        using (var uow = _db.NewUnitOfWork())
        {
            var placed = await new OrderService(uow).PlaceOrderAsync(
                seed.UserId, "12 Nile Street, Cairo",
                new[] { new CartItem { ProductId = seed.LaptopId, Quantity = 1 } });
            Assert.True(placed.Succeeded, placed.Error);
        }

        using (var uow = _db.NewUnitOfWork())
        {
            var result = await new ProductService(uow).DeleteAsync(seed.LaptopId);

            Assert.False(result.Succeeded);
            Assert.Contains("cannot be deleted", result.Error);
        }

        await using var check = _db.NewContext();
        Assert.True(await check.Products.AnyAsync(p => p.Id == seed.LaptopId));
    }

    [Fact]
    public async Task DeleteProduct_ThatWasNeverOrdered_IsRemoved()
    {
        var seed = await _db.SeedAsync();

        using (var uow = _db.NewUnitOfWork())
        {
            var result = await new ProductService(uow).DeleteAsync(seed.PhoneId);
            Assert.True(result.Succeeded, result.Error);
        }

        await using var check = _db.NewContext();
        Assert.False(await check.Products.AnyAsync(p => p.Id == seed.PhoneId));
    }

    [Fact]
    public async Task DeleteCategory_WithProducts_IsRefusedAndTheCategoryStays()
    {
        var seed = await _db.SeedAsync();

        using (var uow = _db.NewUnitOfWork())
        {
            var result = await new CategoryService(uow).DeleteAsync(seed.ComputersId);

            Assert.False(result.Succeeded);
            Assert.Contains("still has products", result.Error);
        }

        await using var check = _db.NewContext();
        Assert.True(await check.Categories.AnyAsync(c => c.Id == seed.ComputersId));
    }

    [Fact]
    public async Task CreateCategory_WithAnExistingName_IsRefused()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new CategoryService(uow).CreateAsync(new Category { Name = "Computers" });

        Assert.False(result.Succeeded);
    }

    // ---------- admin tables ----------

    [Fact]
    public async Task ProductTable_SortsByNameAndCountsFilteredRows()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();
        var service = new ProductService(uow);

        var all = await service.GetTableAsync(new TableQuery(null, 0, 10, "name", false));
        var filtered = await service.GetTableAsync(new TableQuery("Phone", 0, 10, "name", false));

        Assert.Equal(3, all.Total);
        Assert.Equal(new[] { "Dell Laptop 15", "Galaxy Phone", "Pro Workstation" },
            all.Items.Select(p => p.Name).ToArray());
        Assert.Equal(3, filtered.Total);      // total rows never change with the search
        Assert.Equal(1, filtered.Filtered);   // rows that match
    }

    [Fact]
    public async Task ProductTable_UnknownSortColumn_FallsBackToIdInsteadOfFailing()
    {
        await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new ProductService(uow).GetTableAsync(
            new TableQuery(null, 0, 10, "name; DROP TABLE Products", true));

        Assert.Equal(3, result.Items.Count);
    }

    [Fact]
    public async Task CategoryTable_ShowsTheNumberOfProductsOfEachCategory()
    {
        var seed = await _db.SeedAsync();
        using var uow = _db.NewUnitOfWork();

        var result = await new CategoryService(uow).GetTableAsync(new TableQuery(null, 0, 10, "name", false));

        Assert.Equal(2, result.Items.Single(c => c.Id == seed.ComputersId).ProductCount);
        Assert.Equal(1, result.Items.Single(c => c.Id == seed.PhonesId).ProductCount);
    }
}
