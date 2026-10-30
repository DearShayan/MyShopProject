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
        int? brandId,
        int? seriesId,
        string sort = "newest",
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int pageNumber = 1)
    {
        const int pageSize = 12;
        pageNumber = Math.Max(1, pageNumber);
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

        var allActive = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .ToListAsync();

        var roots = allActive
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.Name)
            .ToList();
        var rootIds = roots.Select(r => r.Id).ToHashSet();

        int? rootId = null;
        int? selectedBrandId = brandId;
        int? selectedSeriesId = seriesId;

        if (categoryId.HasValue)
        {
            var selected = allActive.FirstOrDefault(c => c.Id == categoryId.Value);
            if (selected is not null)
            {
                if (selected.ParentId is null)
                {
                    rootId = selected.Id;
                }
                else
                {
                    var parent = allActive.FirstOrDefault(c => c.Id == selected.ParentId);
                    if (parent?.ParentId is int grandParentId)
                    {
                        // series selected via categoryId
                        rootId = grandParentId;
                        selectedBrandId ??= parent.Id;
                        selectedSeriesId ??= selected.Id;
                    }
                    else if (parent is not null)
                    {
                        // brand selected via categoryId
                        rootId = parent.Id;
                        selectedBrandId ??= selected.Id;
                    }
                }
            }
        }

        if (selectedSeriesId.HasValue)
        {
            var series = allActive.FirstOrDefault(c => c.Id == selectedSeriesId.Value);
            var brand = series?.ParentId is int bid
                ? allActive.FirstOrDefault(c => c.Id == bid)
                : null;
            if (series is null || brand is null || brand.ParentId is null || !rootIds.Contains(brand.ParentId.Value))
            {
                selectedSeriesId = null;
            }
            else
            {
                selectedBrandId = brand.Id;
                rootId = brand.ParentId;
            }
        }

        if (selectedBrandId.HasValue)
        {
            var brand = allActive.FirstOrDefault(c => c.Id == selectedBrandId.Value);
            if (brand is null || brand.ParentId is null || !rootIds.Contains(brand.ParentId.Value))
            {
                selectedBrandId = null;
                selectedSeriesId = null;
            }
            else
            {
                rootId = brand.ParentId;
                if (selectedSeriesId.HasValue)
                {
                    var series = allActive.FirstOrDefault(c => c.Id == selectedSeriesId.Value);
                    if (series?.ParentId != brand.Id)
                        selectedSeriesId = null;
                }
            }
        }

        var brandsByCategory = allActive
            .Where(c => c.ParentId != null && rootIds.Contains(c.ParentId.Value))
            .GroupBy(c => c.ParentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BrandOption>)g
                    .OrderBy(c => c.Name)
                    .Select(c => new BrandOption { Id = c.Id, Name = c.Name })
                    .ToList());

        var brandIdSet = brandsByCategory.Values.SelectMany(v => v.Select(b => b.Id)).ToHashSet();
        var seriesByBrand = allActive
            .Where(c => c.ParentId != null && brandIdSet.Contains(c.ParentId.Value))
            .GroupBy(c => c.ParentId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BrandOption>)g
                    .OrderBy(c => c.Name)
                    .Select(c => new BrandOption { Id = c.Id, Name = c.Name })
                    .ToList());

        var brandOptions = rootId.HasValue && brandsByCategory.TryGetValue(rootId.Value, out var brands)
            ? brands
            : Array.Empty<BrandOption>();
        var seriesOptions = selectedBrandId.HasValue && seriesByBrand.TryGetValue(selectedBrandId.Value, out var seriesList)
            ? seriesList
            : Array.Empty<BrandOption>();

        var filterIds = ResolveCategoryFilterIds(allActive, rootId, selectedBrandId, selectedSeriesId);

        var query = _context.Products
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)!
                .ThenInclude(p => p!.Parent)
            .AsNoTracking()
            .Where(p => p.IsActive &&
                        p.Category!.IsActive &&
                        (p.Category.ParentId == null ||
                         (p.Category.Parent!.IsActive &&
                          (p.Category.Parent.ParentId == null || p.Category.Parent.Parent!.IsActive))));

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Description != null && p.Description.Contains(search)));
        }

        if (filterIds is { Count: > 0 })
            query = query.Where(p => filterIds.Contains(p.CategoryId));

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            "price-desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            "name" => query.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        // Pagination
        var totalItems = await query.CountAsync();
        pageNumber = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize)));
        var products = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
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

        var viewModel = new ProductListViewModel
        {
            Products = products,
            RootCategories = roots,
            BrandCategories = brandOptions.Select(b => new Category
            {
                Id = b.Id,
                Name = b.Name,
                ParentId = rootId
            }).ToList(),
            SeriesCategories = seriesOptions.Select(s => new Category
            {
                Id = s.Id,
                Name = s.Name,
                ParentId = selectedBrandId
            }).ToList(),
            BrandsByCategory = brandsByCategory,
            SeriesByBrand = seriesByBrand,
            WishlistedProductIds = wishlistedIds,
            Search = search,
            CategoryId = rootId,
            BrandId = selectedBrandId,
            SeriesId = selectedSeriesId,
            Sort = sort,
            MinPrice = minPrice,
            MaxPrice = maxPrice
        };

        ViewBag.Pagination = new PaginationInfo
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)!
                .ThenInclude(p => p!.Parent)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id.Value &&
                                      p.IsActive &&
                                      p.Category!.IsActive &&
                                      (p.Category.ParentId == null ||
                                       (p.Category.Parent!.IsActive &&
                                        (p.Category.Parent.ParentId == null || p.Category.Parent.Parent!.IsActive))));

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

        var siblingCategoryIds = new List<int> { product.CategoryId };
        if (product.Category?.ParentId is int parentId)
        {
            var siblingIds = await _context.Categories
                .AsNoTracking()
                .Where(c => c.ParentId == parentId && c.IsActive)
                .Select(c => c.Id)
                .ToListAsync();
            siblingCategoryIds = siblingIds;
        }

        var related = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)
            .Where(p => p.IsActive &&
                        p.Category!.IsActive &&
                        siblingCategoryIds.Contains(p.CategoryId) &&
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

    private static HashSet<int>? ResolveCategoryFilterIds(
        IReadOnlyList<Category> allActive,
        int? rootId,
        int? brandId,
        int? seriesId)
    {
        if (seriesId.HasValue)
            return CollectDescendants(allActive, seriesId.Value);

        if (brandId.HasValue)
            return CollectDescendants(allActive, brandId.Value);

        if (!rootId.HasValue)
            return null;

        return CollectDescendants(allActive, rootId.Value);
    }

    private static HashSet<int> CollectDescendants(IReadOnlyList<Category> allActive, int id)
    {
        var ids = new HashSet<int> { id };
        var queue = new Queue<int>();
        queue.Enqueue(id);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in allActive.Where(c => c.ParentId == current))
            {
                if (ids.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }

        return ids;
    }
}
