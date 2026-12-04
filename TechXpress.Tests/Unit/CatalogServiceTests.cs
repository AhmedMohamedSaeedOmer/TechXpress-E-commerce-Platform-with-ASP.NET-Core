using Moq;
using TechXpress.Data.Entities;
using TechXpress.Services.Implementations;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Unit;

public class ProductServiceTests
{
    private readonly UowMocks _m = new();

    private ProductService CreateService() => new(_m.Uow.Object);

    private void GivenCategory(int id = 1) =>
        _m.Categories.Setup(c => c.GetByIdAsync(id)).ReturnsAsync(new Category { Id = id, Name = "Computers" });

    [Fact]
    public async Task Create_ValidProduct_IsSaved()
    {
        GivenCategory();
        var product = TestData.NewProduct(id: 0, name: "  Dell Laptop  ", price: 1000m, stock: 4);

        var result = await CreateService().CreateAsync(product);

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("Dell Laptop", result.Value!.Name);   // trimmed
        _m.Products.Verify(p => p.AddAsync(It.IsAny<Product>()), Times.Once);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData("", 10, 1)]
    [InlineData("   ", 10, 1)]
    [InlineData("Laptop", -1, 1)]
    [InlineData("Laptop", 10, -5)]
    public async Task Create_InvalidData_FailsAndSavesNothing(string name, double price, int stock)
    {
        GivenCategory();
        var product = TestData.NewProduct(id: 0, name: name, price: (decimal)price, stock: stock);

        var result = await CreateService().CreateAsync(product);

        Assert.False(result.Succeeded);
        _m.Products.Verify(p => p.AddAsync(It.IsAny<Product>()), Times.Never);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Create_UnknownCategory_Fails()
    {
        // no category was set up, so the repository returns null
        var result = await CreateService().CreateAsync(TestData.NewProduct(id: 0, categoryId: 77));

        Assert.False(result.Succeeded);
        _m.Products.Verify(p => p.AddAsync(It.IsAny<Product>()), Times.Never);
    }

    // TC-35
    [Fact]
    public async Task Delete_ProductThatIsInOrders_IsRefusedWithAClearMessage()
    {
        var product = TestData.NewProduct(id: 5);
        _m.Products.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(product);
        _m.Products.Setup(p => p.HasOrdersAsync(5)).ReturnsAsync(true);

        var result = await CreateService().DeleteAsync(5);

        Assert.False(result.Succeeded);
        Assert.Contains("cannot be deleted", result.Error);
        _m.Products.Verify(p => p.Remove(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public async Task Delete_ProductThatWasNeverOrdered_IsRemoved()
    {
        var product = TestData.NewProduct(id: 5);
        _m.Products.Setup(p => p.GetByIdAsync(5)).ReturnsAsync(product);
        _m.Products.Setup(p => p.HasOrdersAsync(5)).ReturnsAsync(false);

        var result = await CreateService().DeleteAsync(5);

        Assert.True(result.Succeeded);
        _m.Products.Verify(p => p.Remove(product), Times.Once);
    }

    [Fact]
    public async Task Update_UnknownProduct_Fails()
    {
        var result = await CreateService().UpdateAsync(TestData.NewProduct(id: 404));

        Assert.False(result.Succeeded);
        Assert.Equal("Product not found.", result.Error);
    }

    [Fact]
    public async Task GetProducts_PriceRangeTypedBackwards_IsSwapped()
    {
        decimal? receivedMin = null, receivedMax = null;
        _m.Products
            .Setup(p => p.SearchAsync(It.IsAny<string?>(), It.IsAny<int?>(),
                It.IsAny<decimal?>(), It.IsAny<decimal?>(), It.IsAny<int>(), It.IsAny<int>()))
            .Callback<string?, int?, decimal?, decimal?, int, int>((_, _, min, max, _, _) =>
            {
                receivedMin = min;
                receivedMax = max;
            })
            .ReturnsAsync((Enumerable.Empty<Product>(), 0));

        await CreateService().GetProductsAsync(minPrice: 900m, maxPrice: 100m);

        Assert.Equal(100m, receivedMin);
        Assert.Equal(900m, receivedMax);
    }
}

public class CategoryServiceTests
{
    private readonly UowMocks _m = new();

    private CategoryService CreateService() => new(_m.Uow.Object);

    // TC-36
    [Fact]
    public async Task Delete_CategoryWithProducts_IsRefusedWithAClearMessage()
    {
        var category = new Category { Id = 1, Name = "Computers" };
        _m.Categories.Setup(c => c.GetByIdAsync(1)).ReturnsAsync(category);
        _m.Categories.Setup(c => c.HasProductsAsync(1)).ReturnsAsync(true);

        var result = await CreateService().DeleteAsync(1);

        Assert.False(result.Succeeded);
        Assert.Contains("still has products", result.Error);
        _m.Categories.Verify(c => c.Remove(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task Delete_EmptyCategory_IsRemoved()
    {
        var category = new Category { Id = 1, Name = "Computers" };
        _m.Categories.Setup(c => c.GetByIdAsync(1)).ReturnsAsync(category);
        _m.Categories.Setup(c => c.HasProductsAsync(1)).ReturnsAsync(false);

        var result = await CreateService().DeleteAsync(1);

        Assert.True(result.Succeeded);
        _m.Categories.Verify(c => c.Remove(category), Times.Once);
    }

    [Fact]
    public async Task Create_DuplicateName_Fails()
    {
        _m.Categories.Setup(c => c.NameExistsAsync("Computers", null)).ReturnsAsync(true);

        var result = await CreateService().CreateAsync(new Category { Name = " Computers " });

        Assert.False(result.Succeeded);
        _m.Categories.Verify(c => c.AddAsync(It.IsAny<Category>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_EmptyName_Fails(string name)
    {
        var result = await CreateService().CreateAsync(new Category { Name = name });

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Create_ValidCategory_IsSavedWithATrimmedName()
    {
        var result = await CreateService().CreateAsync(new Category { Name = "  Cameras  " });

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("Cameras", result.Value!.Name);
        _m.Categories.Verify(c => c.AddAsync(It.IsAny<Category>()), Times.Once);
    }
}
