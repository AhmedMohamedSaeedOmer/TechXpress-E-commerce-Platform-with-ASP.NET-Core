using Moq;
using TechXpress.Data.Repositories;

namespace TechXpress.Tests.Helpers;

// One place that wires a mocked Unit of Work with its four mocked repositories.
public class UowMocks
{
    public Mock<IUnitOfWork> Uow { get; } = new();
    public Mock<IProductRepository> Products { get; } = new();
    public Mock<ICategoryRepository> Categories { get; } = new();
    public Mock<IOrderRepository> Orders { get; } = new();
    public Mock<IPaymentRepository> Payments { get; } = new();

    public UowMocks()
    {
        Uow.Setup(u => u.Products).Returns(Products.Object);
        Uow.Setup(u => u.Categories).Returns(Categories.Object);
        Uow.Setup(u => u.Orders).Returns(Orders.Object);
        Uow.Setup(u => u.Payments).Returns(Payments.Object);
        Uow.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);
    }
}
