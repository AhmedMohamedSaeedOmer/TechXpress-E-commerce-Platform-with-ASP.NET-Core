using Microsoft.Extensions.DependencyInjection;
using TechXpress.Services.Implementations;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(
        this IServiceCollection services, Action<StripeSettings>? configureStripe = null)
    {
        var stripe = new StripeSettings();
        configureStripe?.Invoke(stripe);
        services.AddSingleton(stripe);

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IStripeGateway, StripeGateway>();

        // ICartStorage is registered in TechXpress.Web (it needs the HTTP session).
        return services;
    }
}
