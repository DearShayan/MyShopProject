using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Models;

namespace ShopProject.Web.Data;

public static class DbInitializer
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles =
        {
            "Admin",
            "Customer"
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    public static async Task SeedCatalogAsync(ApplicationDbContext db)
    {
        await EnsureStorefrontCategoriesAsync(db);

        if (await db.Products.AnyAsync())
            return;

        var categories = await db.Categories
            .Where(c => c.IsActive)
            .ToListAsync();

        var living = categories.First(c => c.Name == "Living").Id;
        var kitchen = categories.First(c => c.Name == "Kitchen").Id;
        var apparel = categories.First(c => c.Name == "Apparel").Id;
        var desk = categories.First(c => c.Name == "Desk").Id;
        var bath = categories.First(c => c.Name == "Bath").Id;

        db.Products.AddRange(
            new Product
            {
                Name = "Ceramic Pour Jug",
                Description = "Hand-finished stoneware for slow mornings and long tables.",
                Price = 48m,
                Stock = 24,
                CategoryId = kitchen,
                ImageUrl = "/images/product-jug.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Linen Throw",
                Description = "Washed linen with a lived-in drape — couch, bed, or travel.",
                Price = 89m,
                Stock = 18,
                CategoryId = living,
                ImageUrl = "/images/product-linen.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Oak Side Tray",
                Description = "Solid oak tray for books, cups, and the remote that always disappears.",
                Price = 64m,
                Stock = 12,
                CategoryId = living,
                ImageUrl = "/images/product-tray.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Studio Cap",
                Description = "Unstructured cotton cap with a soft brim and clean silhouette.",
                Price = 32m,
                Stock = 40,
                CategoryId = apparel,
                ImageUrl = "/images/product-cap.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Everyday Tee",
                Description = "Heavyweight jersey that keeps its shape after countless washes.",
                Price = 36m,
                Stock = 55,
                CategoryId = apparel,
                ImageUrl = "/images/product-tee.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Brass Desk Lamp",
                Description = "Warm directional light with a weighted base and matte finish.",
                Price = 128m,
                Stock = 9,
                CategoryId = desk,
                ImageUrl = "/images/product-lamp.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Notebook Set",
                Description = "Three softcover notebooks — lined, dotted, and blank.",
                Price = 28m,
                Stock = 70,
                CategoryId = desk,
                ImageUrl = "/images/product-notebook.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Pour-Over Set",
                Description = "Glass carafe and dripper for a clearer cup at home.",
                Price = 72m,
                Stock = 15,
                CategoryId = kitchen,
                ImageUrl = "/images/product-coffee.jpg",
                IsActive = true
            },
            new Product
            {
                Name = "Stone Soap Dish",
                Description = "A quiet ceramic dish that keeps the bar dry between showers.",
                Price = 22m,
                Stock = 30,
                CategoryId = bath,
                ImageUrl = "/images/product-linen.jpg",
                IsActive = true
            });

        await db.SaveChangesAsync();
    }

    public static async Task EnsureStorefrontCategoriesAsync(ApplicationDbContext db)
    {
        var required = new (string Name, string Description)[]
        {
            ("Apparel", "Quiet staples for the week"),
            ("Desk", "Focus-friendly essentials"),
            ("Kitchen", "Tools that earn counter space"),
            ("Living", "Soft forms for everyday rooms"),
            ("Bath", "Soft towels and calm rituals"),
            ("Travel", "Light pieces that go with you")
        };

        var existing = await db.Categories
            .Select(c => c.Name)
            .ToListAsync();

        var missing = required
            .Where(r => !existing.Contains(r.Name))
            .Select(r => new Category
            {
                Name = r.Name,
                Description = r.Description,
                IsActive = true
            })
            .ToList();

        if (missing.Count == 0)
            return;

        db.Categories.AddRange(missing);
        await db.SaveChangesAsync();
    }

    public static string? GetCategoryImageUrl(string categoryName) =>
        categoryName.Trim().ToLowerInvariant() switch
        {
            "apparel" => "/images/product-tee.jpg",
            "desk" => "/images/product-notebook.jpg",
            "kitchen" => "/images/product-coffee.jpg",
            "living" => "/images/product-tray.jpg",
            "bath" => "/images/product-linen.jpg",
            "travel" => "/images/product-cap.jpg",
            _ => null
        };
}
