using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;
using TechXpress.Data.Repositories;

namespace TechXpress.Tests.Helpers;

public record Seeded(
    string UserId, string OtherUserId,
    int ComputersId, int PhonesId,
    int LaptopId, int WorkstationId, int PhoneId);

// A real database engine in memory (SQLite), created fresh for every test class instance.
// Unlike the EF InMemory provider it supports transactions, foreign keys and CHECK constraints.
public sealed class SqliteDb : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public SqliteDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // The model uses SYSUTCDATETIME() as a SQL Server default. SQLite does not know it,
        // so we teach it here.
        _connection.CreateFunction("SYSUTCDATETIME", () => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fffffff"));

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = new ApplicationDbContext(_options);
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext NewContext() => new(_options);

    // Disposing the Unit of Work also disposes its context (the connection stays open).
    public UnitOfWork NewUnitOfWork() => new(NewContext());

    public async Task<Seeded> SeedAsync()
    {
        await using var context = NewContext();

        var user = NewUser("user-1");
        var other = NewUser("user-2");

        var computers = new Category { Name = "Computers" };
        var phones = new Category { Name = "Phones" };

        var laptop = new Product { Name = "Dell Laptop 15", Price = 1000m, StockQuantity = 5, Category = computers };
        var workstation = new Product { Name = "Pro Workstation", Price = 30000m, StockQuantity = 5, Category = computers };
        var phone = new Product { Name = "Galaxy Phone", Price = 500m, StockQuantity = 2, Category = phones };

        context.AddRange(user, other, computers, phones, laptop, workstation, phone);
        await context.SaveChangesAsync();

        return new Seeded(user.Id, other.Id, computers.Id, phones.Id, laptop.Id, workstation.Id, phone.Id);
    }

    private static ApplicationUser NewUser(string id) => new()
    {
        Id = id,
        UserName = $"{id}@test.com",
        NormalizedUserName = $"{id}@test.com".ToUpperInvariant(),
        Email = $"{id}@test.com",
        NormalizedEmail = $"{id}@test.com".ToUpperInvariant(),
        FullName = $"Test {id}"
    };

    public void Dispose() => _connection.Dispose();
}
