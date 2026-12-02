using Microsoft.AspNetCore.Identity;
using TechXpress.Data;
using TechXpress.Data.Data;
using TechXpress.Data.Entities;
using TechXpress.Services;

var builder = WebApplication.CreateBuilder(args);

// Data layer: DbContext + Unit of Work
builder.Services.AddDataLayer(
    builder.Configuration.GetConnectionString("DefaultConnection")!);

// Business services
builder.Services.AddServices();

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

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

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