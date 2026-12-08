<div align="center">

# 🛒 TechXpress

### ⚡ Your one-stop online store for laptops, phones and cameras

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-5C2D91?style=for-the-badge&logo=dotnet&logoColor=white)
![EF Core](https://img.shields.io/badge/EF_Core-8-2563EB?style=for-the-badge)
![SQL Server](https://img.shields.io/badge/SQL_Server-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Stripe](https://img.shields.io/badge/Stripe-635BFF?style=for-the-badge&logo=stripe&logoColor=white)

![Bootstrap](https://img.shields.io/badge/Bootstrap-7952B3?style=flat-square&logo=bootstrap&logoColor=white)
![jQuery](https://img.shields.io/badge/jQuery-0769AD?style=flat-square&logo=jquery&logoColor=white)
![xUnit](https://img.shields.io/badge/xUnit-74_tests-16A34A?style=flat-square)
![Architecture](https://img.shields.io/badge/Architecture-N--Tier-F59E0B?style=flat-square)

</div>

---

## 📖 About

TechXpress is an e-commerce web application for electronics. Customers browse the catalog, fill a cart and pay with Stripe. Admins manage products, categories and orders from a dashboard.

## ✨ Features

### 🧑‍💻 Customer
- 📝 Register, log in and manage a profile
- 🔎 Browse products, search by keyword and filter by category
- 🛍️ Add, update and remove cart items (the cart lives in the session)
- 💳 Check out and pay through Stripe
- 📦 View order history and cancel an order that has not shipped

### 🛠️ Admin
- 📊 Dashboard with a store overview
- 📱 Add, edit and delete products, including images
- 🗂️ Manage categories
- 🚚 View orders and move them through their statuses
- 🔒 Admin pages are restricted to the Admin role

### 📏 Business rules
- 🎁 A subtotal of 50,000 or more gets a **10% discount**.
- 🔁 Saving an order and reducing stock happen in one transaction. If anything fails, nothing is saved.
- 💰 Prices come from the database, never from the browser.
- ♻️ Cancelling an order restores the stock.

## 🏗️ Architecture

The solution uses an N-Tier structure with the Repository pattern, Unit of Work and Dependency Injection.

```mermaid
flowchart TD
    W["🌐 TechXpress.Web<br/>Controllers, Views, Admin area"]
    S["⚙️ TechXpress.Services<br/>Business logic, Stripe gateway"]
    D["🗄️ TechXpress.Data<br/>Entities, Repositories, Unit of Work"]
    DB[("🧱 SQL Server")]
    T["🧪 TechXpress.Tests"]
    W --> S --> D --> DB
    T -.-> S
    T -.-> D
    style W fill:#2563eb,color:#fff,stroke:#1e40af
    style S fill:#7c3aed,color:#fff,stroke:#5b21b6
    style D fill:#0891b2,color:#fff,stroke:#0e7490
    style DB fill:#334155,color:#fff,stroke:#1e293b
    style T fill:#16a34a,color:#fff,stroke:#15803d
```

| Project | Responsibility |
| --- | --- |
| 🌐 TechXpress.Web | Controllers, Razor views, Admin area, session cart |
| ⚙️ TechXpress.Services | Cart, orders, payments, products, categories, profile, Stripe gateway |
| 🗄️ TechXpress.Data | Entities, DbContext, repositories, Unit of Work, migrations, seeder |
| 🧪 TechXpress.Tests | Unit and integration tests |

## 🗃️ Database

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : has
    ASPNETUSERS ||--o{ ORDERS : places
    ORDERS ||--|{ ORDERDETAILS : contains
    PRODUCTS ||--o{ ORDERDETAILS : "is bought in"
    ORDERS ||--o{ PAYMENTS : "is paid by"
```

The full design is in `TechXpress_Database_Design.docx`.

## 🔄 Order lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Paid: Stripe payment confirmed
    Pending --> Cancelled
    Paid --> Shipped
    Paid --> Cancelled
    Shipped --> Delivered
    Delivered --> [*]
    Cancelled --> [*]
```

## 🧰 Tech stack

| | Technology |
| --- | --- |
| 💻 Backend | C#, .NET 8, ASP.NET Core MVC |
| 🗄️ Data | Entity Framework Core 8, SQL Server |
| 🔐 Auth | ASP.NET Core Identity (roles: Admin and Customer) |
| 💳 Payments | Stripe.net |
| 🎨 Frontend | Bootstrap, jQuery, DataTables |
| 🧪 Testing | xUnit, Moq, SQLite in memory |

## 🚀 Getting started

### ✅ Requirements

- .NET 8 SDK
- SQL Server, SQL Server Express or LocalDB
- A Stripe account in test mode (free)
- Visual Studio 2022 or newer, or the `dotnet` CLI

### 1️⃣ Clone the repository

```
git clone https://github.com/AhmedMohamedSaeedOmer/TechXpress-E-commerce-Platform-with-ASP.NET-Core.git
cd TechXpress-E-commerce-Platform-with-ASP.NET-Core
```

### 2️⃣ Set the connection string

Open `TechXpress.Web/appsettings.json` and change `DefaultConnection` so the server name matches your machine. Common values:

- LocalDB: `(localdb)\MSSQLLocalDB`
- SQL Server Express: `localhost\SQLEXPRESS`

You can also keep it out of the file with user secrets:

```
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project TechXpress.Web
```

### 3️⃣ Add the secrets

The app reads the admin account and the Stripe keys from user secrets, so they never go into Git. Run these from the solution folder:

```
dotnet user-secrets set "Seed:AdminEmail" "admin@techxpress.com" --project TechXpress.Web
dotnet user-secrets set "Seed:AdminPassword" "<a strong password>" --project TechXpress.Web
dotnet user-secrets set "Stripe:SecretKey" "<sk_test_...>" --project TechXpress.Web
dotnet user-secrets set "Stripe:PublishableKey" "<pk_test_...>" --project TechXpress.Web
```

> [!NOTE]
> The admin password needs at least 8 characters. The Stripe keys are on the Developers page of your Stripe dashboard. The currency defaults to `usd` and can be changed with `Stripe:Currency`.

### 4️⃣ Run

```
dotnet run --project TechXpress.Web
```

On first start the app applies the migrations, creates the database, adds the Admin and Customer roles, creates the admin account and loads sample categories and products. You do not need to run `dotnet ef database update` yourself.

🌍 Open https://localhost:7044 (or http://localhost:5269). The admin dashboard is at `/Admin`.

### 💳 Test payments

Use Stripe test mode with the card number `4242 4242 4242 4242`, any future expiry date and any CVC.

## 🧪 Running the tests

```
dotnet test
```

The suite has **74 tests**. Unit tests use xUnit and Moq with mocked repositories and a mocked Stripe gateway. Integration tests use SQLite in memory with the real Unit of Work. See `TechXpress.Tests/TESTS.md` for the list of test cases and what each one covers.

## 📁 Project structure

```
TechXpress.sln
├── TechXpress.Web/        Controllers, Views, Areas/Admin, Infrastructure
├── TechXpress.Services/   Interfaces, Implementations, Models, Common
├── TechXpress.Data/       Entities, Data, Repositories, Migrations
└── TechXpress.Tests/      Unit, Integration, Helpers
```

## 🗄️ Working with the database

Create a new migration after changing an entity:

```
dotnet ef migrations add <MigrationName> --project TechXpress.Data --startup-project TechXpress.Web
```

Then start the app, or run:

```
dotnet ef database update --project TechXpress.Data --startup-project TechXpress.Web
```

> [!WARNING]
> Tell the team before changing tables so two migrations do not conflict.

## 🔐 Security notes

- 🚫 Never commit passwords or Stripe keys. Keep them in user secrets.
- 💳 Card details are handled by Stripe and are never stored in our database.
- 🛡️ Anti-forgery tokens protect forms and AJAX calls.

---

<div align="center">

Made with ❤️ using ASP.NET Core

</div>
