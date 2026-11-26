using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TechXpress.Data.Entities;

namespace TechXpress.Data.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        string adminEmail,
        string adminPassword)
    {
        await context.Database.MigrateAsync();

        // Roles
        foreach (var role in new[] { "Admin", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Admin account
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Store Admin",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        // Categories and sample products
        if (!await context.Categories.AnyAsync())
        {
            var laptops = new Category { Name = "Laptops", Description = "Laptops and notebooks" };
            var mobiles = new Category { Name = "Mobile Phones", Description = "Smartphones" };
            var cameras = new Category { Name = "Cameras", Description = "Digital cameras" };

            context.Categories.AddRange(laptops, mobiles, cameras);

            context.Products.AddRange(
                new Product { Name = "Sample Laptop 15\"", Description = "Sample product", Price = 25000m, StockQuantity = 10, Category = laptops },
                new Product { Name = "Sample Ultrabook 14\"", Description = "Sample product", Price = 32000m, StockQuantity = 5, Category = laptops },
                new Product { Name = "Sample Smartphone 128GB", Description = "Sample product", Price = 12000m, StockQuantity = 20, Category = mobiles },
                new Product { Name = "Sample Smartphone 256GB", Description = "Sample product", Price = 16000m, StockQuantity = 15, Category = mobiles },
                new Product { Name = "Sample Mirrorless Camera", Description = "Sample product", Price = 28000m, StockQuantity = 6, Category = cameras },
                new Product { Name = "Sample Action Camera", Description = "Sample product", Price = 9000m, StockQuantity = 12, Category = cameras });

            await context.SaveChangesAsync();
        }
    }
}
