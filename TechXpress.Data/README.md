# TechXpress.Data setup

## 1. Packages
- TechXpress.Data: already listed in the .csproj.
- TechXpress.Web: `dotnet add TechXpress.Web package Microsoft.EntityFrameworkCore.Design`
  and add a project reference to TechXpress.Data.

## 2. Connection string (TechXpress.Web/appsettings.json)
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=TechXpressDb;Trusted_Connection=True;TrustServerCertificate=True"
}

## 3. Program.cs (TechXpress.Web)
builder.Services.AddDbContext<ApplicationDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// after builder.Build():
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

Keep Seed:AdminEmail and Seed:AdminPassword in user-secrets, not in git:
  dotnet user-secrets set "Seed:AdminEmail" "admin@techxpress.com" --project TechXpress.Web
  dotnet user-secrets set "Seed:AdminPassword" "<strong password>" --project TechXpress.Web

## 4. Create the database
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project TechXpress.Data --startup-project TechXpress.Web
dotnet ef database update --project TechXpress.Data --startup-project TechXpress.Web

## 5. Optional: export a SQL script for the whole schema
dotnet ef migrations script --project TechXpress.Data --startup-project TechXpress.Web -o TechXpress.sql
