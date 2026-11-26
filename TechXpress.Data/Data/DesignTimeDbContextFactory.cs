using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TechXpress.Data.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
.UseSqlServer(@"Server=localhost\SQLEXPRESS;Database=TechXpress;Trusted_Connection=True;TrustServerCertificate=True").Options;

        return new ApplicationDbContext(options);
    }
}