using Microsoft.Extensions.DependencyInjection;
using TechXpress.Services.Implementations;
using TechXpress.Services.Interfaces;

namespace TechXpress.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        return services;
    }
}
