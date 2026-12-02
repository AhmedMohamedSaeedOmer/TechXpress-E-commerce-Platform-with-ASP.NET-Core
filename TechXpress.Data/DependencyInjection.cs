using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TechXpress.Data.Data;
using TechXpress.Data.Repositories;

namespace TechXpress.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddDataLayer(
        this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
