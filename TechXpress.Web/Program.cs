using System.Globalization;
using Microsoft.AspNetCore.Identity;
using TechXpress.Data;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;
using TechXpress.Services;
using TechXpress.Services.Interfaces;
using TechXpress.Web.Infrastructure;

// Numbers in forms (for example 1234.50) always use the dot, whatever the language of Windows.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Data layer: DbContext + Unit of Work
builder.Services.AddDataLayer(
    builder.Configuration.GetConnectionString("DefaultConnection")!);

// Business services (Stripe keys come from user secrets, never from git)
builder.Services.AddServices(stripe =>
{
    stripe.SecretKey = builder.Configuration["Stripe:SecretKey"] ?? string.Empty;
    stripe.PublishableKey = builder.Configuration["Stripe:PublishableKey"] ?? string.Empty;
    stripe.Currency = builder.Configuration["Stripe:Currency"] ?? "usd";
});

// Session State for the cart
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(60);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICartStorage, SessionCartStorage>();

// Product pictures uploaded by the admin
builder.Services.AddScoped<ProductImageStorage>();

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();

// AJAX calls send the anti-forgery token in this header
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// /Admin/... pages live in the Admin area (/Admin alone opens the products page)
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Products}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed roles, admin and sample data (DbSeeder runs MigrateAsync itself)
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    await DbSeeder.SeedAsync(
        sp.GetRequiredService<ApplicationDbContext>(),
        sp.GetRequiredService<UserManager<ApplicationUser>>(),
        sp.GetRequiredService<RoleManager<IdentityRole>>(),
        builder.Configuration["Seed:AdminEmail"]!,
        builder.Configuration["Seed:AdminPassword"]!);
}

app.Run();
