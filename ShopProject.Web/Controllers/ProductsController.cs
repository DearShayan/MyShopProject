using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

public class ProductsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProductsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        string? search,
        int? categoryId,
        string sort = "newest",
        decimal? minPrice = null,
        decimal? maxPrice = null)
    {
        search = search?.Trim();
        sort = sort?.Trim().ToLowerInvariant() switch
        {
            "price-asc" => "price-asc",
            "price-desc" => "price-desc",
            "name" => "name",
            _ => "newest"
        };

        if (minPrice < 0) minPrice = 0;
        if (maxPrice < 0) maxPrice = 0;
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            (minPrice, maxPrice) = (maxPrice, minPrice);

        var query = _context.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .Where(p => p.IsActive && p.Category!.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Description != null && p.Description.Contains(search)));
        }

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var products = await query.ToListAsync();
        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var wishlistedIds = new HashSet<int>();
        var userId = _userManager.GetUserId(User);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var ids = await _context.WishlistItems
                .AsNoTracking()
                .Where(w => w.ApplicationUserId == userId &&
                            products.Select(p => p.Id).Contains(w.ProductId))
                .Select(w => w.ProductId)
                .ToListAsync();
            wishlistedIds = ids.ToHashSet();
        }

        return View(new ProductListViewModel
        {
            Products = products,
            Categories = categories,
            WishlistedProductIds = wishlistedIds,
            Search = search,
            CategoryId = categoryId,
            Sort = sort,
            MinPrice = minPrice,
            MaxPrice = maxPrice
        });
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id.Value &&
                                      p.IsActive &&
                                      p.Category!.IsActive);

        if (product is null)
            return NotFound();

        var reviews = await _context.ProductReviews
            .AsNoTracking()
            .Where(r => r.ProductId == product.Id && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .ToListAsync();

        var average = await _context.ProductReviews
            .Where(r => r.ProductId == product.Id && r.IsApproved)
            .Select(r => (double?)r.Rating)
            .AverageAsync() ?? 0d;

        var reviewCount = await _context.ProductReviews
            .CountAsync(r => r.ProductId == product.Id && r.IsApproved);

        var related = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive &&
                        p.Category!.IsActive &&
                        p.CategoryId == product.CategoryId &&
                        p.Id != product.Id)
            .OrderByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync();

        var userId = _userManager.GetUserId(User);
        var isWishlisted = false;
        var canReview = false;
        ProductReview? currentReview = null;

        if (!string.IsNullOrWhiteSpace(userId))
        {
            isWishlisted = await _context.WishlistItems
                .AnyAsync(w => w.ApplicationUserId == userId && w.ProductId == product.Id);

            currentReview = await _context.ProductReviews
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.ProductId == product.Id &&
                                          r.ApplicationUserId == userId);

            canReview = await _context.OrderItems
                .AnyAsync(i => i.ProductId == product.Id &&
                               i.Order != null &&
                               i.Order.ApplicationUserId == userId &&
                               i.Order.Status != OrderStatuses.Cancelled);
        }

        return View(new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            RelatedProducts = related,
            IsWishlisted = isWishlisted,
            CanReview = canReview,
            CurrentUserReview = currentReview,
            AverageRating = average,
            ReviewCount = reviewCount
        });
    }
}
