using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // creates the AspNet* Identity tables

        builder.Entity<Category>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<Product>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasColumnType("nvarchar(max)");
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
            e.Property(x => x.StockQuantity).HasDefaultValue(0);
            e.Property(x => x.ImageUrl).HasMaxLength(500);

            e.HasIndex(x => x.Name).HasDatabaseName("IX_Products_Name");
            e.HasIndex(x => x.CategoryId);

            e.HasOne(x => x.Category)
             .WithMany(c => c.Products)
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "[Price] >= 0");
                t.HasCheckConstraint("CK_Products_StockQuantity", "[StockQuantity] >= 0");
            });
        });

        builder.Entity<Order>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.OrderDate).HasDefaultValueSql("SYSUTCDATETIME()");
            e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Status).IsRequired().HasMaxLength(30).HasDefaultValue(OrderStatus.Pending);
            e.Property(x => x.ShippingAddress).IsRequired().HasMaxLength(500);

            e.HasIndex(x => x.UserId);

            e.HasOne(x => x.User)
             .WithMany(u => u.Orders)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict);

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Orders_TotalAmount", "[TotalAmount] >= 0");
                t.HasCheckConstraint("CK_Orders_Status",
                    "[Status] IN ('Pending','Paid','Shipped','Delivered','Cancelled')");
            });
        });

        builder.Entity<OrderDetail>(e =>
        {
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");

            e.HasIndex(x => new { x.OrderId, x.ProductId }).IsUnique();

            e.HasOne(x => x.Order)
             .WithMany(o => o.OrderDetails)
             .HasForeignKey(x => x.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Product)
             .WithMany(p => p.OrderDetails)
             .HasForeignKey(x => x.ProductId)
             .OnDelete(DeleteBehavior.Restrict);

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_OrderDetails_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_OrderDetails_UnitPrice", "[UnitPrice] >= 0");
            });
        });

        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.StripePaymentIntentId).IsRequired().HasMaxLength(100);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.PaymentStatus).IsRequired().HasMaxLength(30);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            e.HasIndex(x => x.OrderId);
            e.HasIndex(x => x.StripePaymentIntentId).IsUnique();

            e.HasOne(x => x.Order)
             .WithMany(o => o.Payments)
             .HasForeignKey(x => x.OrderId)
             .OnDelete(DeleteBehavior.Restrict);

            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");
                t.HasCheckConstraint("CK_Payments_PaymentStatus",
                    "[PaymentStatus] IN ('Succeeded','Failed','Cancelled')");
            });
        });
    }
}
