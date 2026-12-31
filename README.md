# ShopProject

A full-stack ASP.NET Core MVC e-commerce demo targeting .NET 10.

## Stack

- ASP.NET Core MVC + Razor Pages
- .NET 10
- Entity Framework Core 10
- SQL Server LocalDB / SQL Server
- ASP.NET Core Identity with `Admin` and `Customer` roles
- Session-based cart
- Responsive custom UI (desktop/tablet/mobile)

## Included features

1. Security: role-based Admin/Customer authorization, anti-forgery protection, lockout settings, secure cookies and security headers.
2. Users: Admin search/filter, create user, role switching, lock/unlock and safe deletion rules.
3. Orders: order history, detailed order pages, status management, cancellation with inventory restore and reactivation stock checks.
4. Cart & Checkout: live stock/price refresh, validation, shipping calculation, transactional checkout and clear order confirmation.
5. Product Images: local JPG/JPEG/PNG/WEBP upload up to 5 MB, image signature validation, preview, replace/remove and managed-file cleanup.
6. Search & Filtering: catalog search, category filter, price range and sorting by newest/name/price.
7. Wishlist: authenticated add/remove/toggle, dedicated wishlist page and clear action.
8. Reviews & Ratings: verified-purchase reviews, one review per user/product, rating summary and Admin moderation.
9. Payment demo: Demo Card flow and Cash on Delivery, payment status/reference tracking; no real card details are stored.
10. Admin Dashboard: products, users, categories, orders, revenue, average order value, low stock, recent orders and top products.
11. Responsive UI: redesigned storefront, admin panel, cards, tables, forms and mobile navigation.
12. Deployment foundation: production exception handling, HSTS, security headers, health endpoint, Dockerfile, production settings template and publish script.

## Fresh Windows / Fresh Database setup

1. Install Visual Studio with **ASP.NET and web development**.
2. Install the **.NET 10 SDK**.
3. Make sure SQL Server LocalDB is installed.
4. Open `ShopProject.slnx` in Visual Studio.
5. Set `ShopProject.Web` as the startup project.
6. Open **Package Manager Console** and set **Default project** to `ShopProject.Web`.
7. If you want a completely fresh DB, run:

```powershell
Drop-Database
```

8. Build the project, then apply all migrations:

```powershell
Get-Migration
Update-Database
```

The configured development connection is:

```text
Server=(localdb)\MSSQLLocalDB
Database=ShopProjectDb
```

The latest migration adds Wishlist/Reviews/Payment data and aligns the `Order.Status` column length with the current model.

9. For local login/register reCAPTCHA checks, copy `.env.example` to `ShopProject.Web/.env` and set `Recaptcha__SecretKey` (and optional ShopBot keys). Site key remains in `appsettings.Development.json`; do not commit secrets.

10. Run with `Ctrl + F5` or the Visual Studio Run button.

## Roles

The application seeds these roles automatically:

- `Admin`
- `Customer`

New registrations receive `Customer` by default. To make a fresh account Admin, use the Admin Users page after assigning the first Admin, or configure `AdminEmail` in configuration before startup.

## Main routes

```text
/
/Products
/Wishlist
/Cart
/Checkout
/Orders

/Admin/Dashboard
/Admin/Products
/Admin/Categories
/Admin/Orders
/Admin/Users
/Admin/Reviews
```

Health check:

```text
/health
```

## Production

Use `appsettings.Production.example.json` as a template for a real SQL Server connection and Admin email. Do not commit real credentials or API keys.

### SEO public URL

Set `Seo:PublicBaseUrl` to the site's public HTTPS origin after deployment (origin only; no path, query, or trailing slash), for example using an environment variable:

```powershell
$env:Seo__PublicBaseUrl = "https://www.example.com"
```

In Azure App Service or another hosting platform, add an application setting named `Seo__PublicBaseUrl`. The matching JSON key is `Seo:PublicBaseUrl`. `appsettings.json` intentionally leaves it empty and contains no domain or secrets. Without this setting, development omits canonical/absolute social URLs; its generated sitemap and robots sitemap line use the current local request origin only while running in Development. Production returns a sitemap-unavailable response until the public origin is configured.

Docker build/run example (run from the repository root):

```powershell
docker build -t shopproject -f ShopProject.Web/Dockerfile .
docker run -p 8080:8080 shopproject
```

The sample container disables ASP.NET Core's app-level HTTPS redirect because TLS is expected to terminate at a reverse proxy/load balancer. For a public deployment, enforce HTTPS at that edge layer. For publishing from Windows, `publish.ps1` creates a framework-dependent publish folder. For a multi-instance production deployment, replace the in-memory session store with a shared distributed cache such as Redis.

## Important payment note

Payment is intentionally a **demo/test flow**. `DemoCard` marks an order as paid and creates a demo reference; `CashOnDelivery` leaves payment pending. No real payment gateway is connected and no real card information should be entered.


## Database reset / migrations

For a fresh LocalDB database, open Package Manager Console with `ShopProject.Web` selected and run:

```powershell
Drop-Database
Update-Database
```

The project includes the `FixPendingModelChanges` migration after the wishlist/reviews/payment migration so a clean database reaches the current model without pending changes.

## Health check

With the app running over HTTPS, open `/health`. A healthy database returns HTTP 200; an unavailable database returns HTTP 503.
