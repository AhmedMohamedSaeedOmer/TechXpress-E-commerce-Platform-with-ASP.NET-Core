using Microsoft.EntityFrameworkCore.Storage;
using TechXpress.Data.Data;

namespace TechXpress.Data.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _db;
    private IDbContextTransaction? _tx;

    public UnitOfWork(ApplicationDbContext db)
    {
        _db = db;
        Products = new ProductRepository(db);
        Categories = new CategoryRepository(db);
        Orders = new OrderRepository(db);
        Payments = new PaymentRepository(db);
    }

    public IProductRepository Products { get; }
    public ICategoryRepository Categories { get; }
    public IOrderRepository Orders { get; }
    public IPaymentRepository Payments { get; }

    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();

    public async Task BeginTransactionAsync() =>
        _tx = await _db.Database.BeginTransactionAsync();

    public async Task CommitAsync()
    {
        if (_tx is null) return;
        await _db.SaveChangesAsync();
        await _tx.CommitAsync();
        await _tx.DisposeAsync();
        _tx = null;
    }

    public async Task RollbackAsync()
    {
        if (_tx is null) return;
        await _tx.RollbackAsync();
        await _tx.DisposeAsync();
        _tx = null;
    }

    public void Dispose()
    {
        _tx?.Dispose();
        _db.Dispose();
    }
}
