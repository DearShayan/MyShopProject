# ShopProject

ASP.NET Core MVC e-commerce demo on **.NET 10**: storefront, admin panel, Identity, cart/checkout, wishlist, reviews, support tickets, and ShopBot (optional AI assistant).

## Prerequisites

Install these before you run the app:

| Requirement | Notes |
|-------------|--------|
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | `dotnet --version` should show 10.x |
| **SQL Server LocalDB** (Windows) | Ships with Visual Studio; or [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) |
| **Visual Studio 2022+** (optional) | Workload: *ASP.NET and web development* |

Default database (see `ShopProject.Web/appsettings.json`):

```text
Server=(localdb)\MSSQLLocalDB;Database=ShopProjectDb;Trusted_Connection=True;...
```

On Linux/macOS, point `ConnectionStrings:DefaultConnection` at a real SQL Server instance (Docker or cloud).

---

## Quick start (command line)

From the repository root:

```powershell
git clone https://github.com/DearShayan/MyShopProject.git
cd MyShopProject
```

### 1. Local secrets (Development only)

The app loads `ShopProject.Web/.env` in Development. **Do not commit `.env`.**

```powershell
copy .env.example ShopProject.Web\.env
```

Edit `ShopProject.Web/.env`:

| Variable | Required for | Notes |
|----------|----------------|-------|
| `Recaptcha__SecretKey` | Login / Register | [Google reCAPTCHA](https://www.google.com/recaptcha/admin) **secret** key |
| `OpenAI__ApiKey` | ShopBot AI replies | Optional; leave empty to disable the provider |
| `ShopBot__BaseUrl`, `ShopBot__Model` | ShopBot | Defaults in `.env.example` |

The reCAPTCHA **site** key for local dev is already in `appsettings.Development.json` (public key).

### 2. Run the web app

```powershell
cd ShopProject.Web
dotnet restore
dotnet run --launch-profile https
```

On first run in **Development**, the app will:

- Apply EF Core **migrations** automatically (`MigrateAsync`)
- Seed roles (`Admin`, `Customer`) and sample catalog data

Open:

- Storefront: `https://localhost:7075`
- HTTP only profile: `dotnet run --launch-profile http` → `http://localhost:5010`
- Health: `/health` (200 if DB is reachable)

Trust the dev HTTPS certificate if the browser warns you (`dotnet dev-certs https --trust` on Windows).

### 3. Create an admin user

1. Register a new account at `/Identity/Account/Register`.
2. Either:
   - Promote that email to **Admin** from another admin via **Admin → Users**, **or**
   - Set `AdminEmail` to that email in configuration before startup (user must already exist), e.g. User Secrets or environment: `AdminEmail=you@example.com`.

New registrations get the **Customer** role by default.

### 4. Run tests (optional)

From the repository root:

```powershell
dotnet test ShopProject.Web.Tests/ShopProject.Web.Tests.csproj
```

---

## Quick start (Visual Studio)

1. Open `ShopProject.slnx`.
2. Set **ShopProject.Web** as the startup project.
3. Copy `.env.example` → `ShopProject.Web\.env` and fill secrets (see table above).
4. Choose the **https** launch profile and run (**Ctrl+F5** or F5).

Migrations run automatically in Development when the app starts. To reset LocalDB manually, open **Package Manager Console**, set default project to `ShopProject.Web`, then:

```powershell
Drop-Database
Update-Database
```

---

## Configuration overview

| Setting | Where | Committed? |
|---------|--------|------------|
| DB connection (LocalDB) | `appsettings.json` | Yes (dev template only) |
| Production DB + `AdminEmail` | `appsettings.Production.json` (you create from example) | **No** — use `appsettings.Production.example.json` as template |
| reCAPTCHA site key | `appsettings.Development.json` | Yes |
| reCAPTCHA secret, API keys | `ShopProject.Web/.env` or environment variables | **Never commit** |
| Public site URL (SEO/sitemap) | `Seo__PublicBaseUrl` env / `Seo:PublicBaseUrl` | Set in production hosting |

Production template:

```powershell
copy ShopProject.Web\appsettings.Production.example.json ShopProject.Web\appsettings.Production.json
# Edit connection string and AdminEmail locally — do not commit this file.
```

---

## Main routes

```text
/                    Home & catalog
/Products            Browse / search / filter
/Cart, /Checkout     Cart and checkout (demo payments)
/Orders, /Wishlist   Authenticated customer areas
/Admin/Dashboard     Admin panel (Admin role)
/health              JSON health check
```

---

## Docker

From the repository root:

```powershell
docker build -t shopproject -f ShopProject.Web/Dockerfile .
docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="YOUR_CONNECTION" shopproject
```

The sample image listens on HTTP port **8080** and sets `DisableHttpsRedirection=true` (terminate TLS at your reverse proxy).

Windows publish folder (framework-dependent):

```powershell
cd ShopProject.Web
.\publish.ps1
```

---

## Production notes

- Set `Seo:PublicBaseUrl` to your public HTTPS origin (no trailing slash), e.g. `Seo__PublicBaseUrl=https://www.example.com`, or sitemap generation stays disabled in production.
- Payments are **demo only** (`DemoCard` / `CashOnDelivery`) — no real gateway.
- Multi-instance deployments: replace in-memory sessions with a shared store (e.g. Redis).

---

## Stack & features (summary)

ASP.NET Core MVC + Razor Pages, EF Core 10, SQL Server, Identity (`Admin` / `Customer`), session cart, responsive storefront and admin UI, product uploads, reviews, support chat (SignalR), optional ShopBot, security headers, Dockerfile, and health endpoint.