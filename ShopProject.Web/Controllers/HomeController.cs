using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var activeProducts = _context.Products
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)!
                .ThenInclude(p => p!.Parent)
            .AsNoTracking()
            .Where(p => p.IsActive &&
                        p.Stock > 0 &&
                        p.Category!.IsActive &&
                        (p.Category.ParentId == null ||
                         (p.Category.Parent!.IsActive &&
                          (p.Category.Parent.ParentId == null || p.Category.Parent.Parent!.IsActive))));

        var newest = await activeProducts
            .OrderByDescending(p => p.CreatedAt)
            .Take(8)
            .ToListAsync();

        var preferredOrder = new[]
        {
            "Gaming PCs", "Laptops", "GPU", "CPU", "RAM", "SSD", "Motherboard", "Power", "Cooling"
        };
        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentId == null)
            .ToListAsync();

        categories = categories
            .OrderBy(c =>
            {
                var index = Array.IndexOf(preferredOrder, c.Name);
                return index < 0 ? 100 + c.Name.Length : index;
            })
            .ThenBy(c => c.Name)
            .Take(9)
            .ToList();

        var categoryIds = categories.Select(c => c.Id).ToList();
        var allCats = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new { c.Id, c.ParentId })
            .ToListAsync();

        List<int> Descendants(int rootId)
        {
            var ids = new HashSet<int> { rootId };
            var queue = new Queue<int>();
            queue.Enqueue(rootId);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var child in allCats.Where(c => c.ParentId == current))
                {
                    if (ids.Add(child.Id))
                        queue.Enqueue(child.Id);
                }
            }

            return ids.ToList();
        }

        var idsByRoot = categoryIds.ToDictionary(id => id, Descendants);
        var allCountIds = idsByRoot.Values.SelectMany(x => x).Distinct().ToList();
        var rawCounts = await _context.Products
            .AsNoTracking()
            .Where(p => allCountIds.Contains(p.CategoryId) && p.IsActive && p.Stock > 0)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        var counts = categoryIds.ToDictionary(
            id => id,
            id => idsByRoot[id].Sum(cid => rawCounts.GetValueOrDefault(cid)));

        var model = new HomeViewModel
        {
            FeaturedProducts = newest.Take(4).ToList(),
            NewArrivals = newest,
            Categories = categories,
            CategoryCards = categories.Select(c => new CategoryCardViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                ImageUrl = DbInitializer.GetCategoryImageUrl(c.Name),
                ProductCount = counts.GetValueOrDefault(c.Id)
            }).ToList(),
            TotalProducts = await activeProducts.CountAsync(),
            TotalCategories = await _context.Categories
                .AsNoTracking()
                .CountAsync(c => c.IsActive && c.ParentId == null)
        };

        var userId = _userManager.GetUserId(User);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var wishlisted = await _context.WishlistItems
                .AsNoTracking()
                .Where(w => w.ApplicationUserId == userId)
                .Select(w => w.ProductId)
                .ToListAsync();

            ViewData["WishlistedProductIds"] = wishlisted.ToHashSet();
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFoundPage()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        return View("NotFound");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
