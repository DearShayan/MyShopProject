using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, string? status, string? level, int? parentId, int pageNumber = 1)
    {
        const int pageSize = 20;
        pageNumber = Math.Max(1, pageNumber);
        search = search?.Trim();
        status = status?.ToLowerInvariant();
        level = level?.ToLowerInvariant();

        var query = _context.Categories.AsNoTracking()
            .Include(c => c.Parent)!.ThenInclude(p => p!.Parent)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.Name.Contains(search) ||
                (c.Description != null && c.Description.Contains(search)) ||
                (c.Parent != null && c.Parent.Name.Contains(search)) ||
                (c.Parent != null && c.Parent.Parent != null && c.Parent.Parent.Name.Contains(search)) ||
                (c.Parent != null && (c.Parent.Name + " \u203A " + c.Name).Contains(search)) ||
                (c.Parent != null && c.Parent.Parent != null && (c.Parent.Parent.Name + " \u203A " + c.Parent.Name + " \u203A " + c.Name).Contains(search)));
        }
        if (status == "active") query = query.Where(c => c.IsActive);
        else if (status == "inactive") query = query.Where(c => !c.IsActive);
        else status = null;

        if (level == "root") query = query.Where(c => c.ParentId == null);
        else if (level == "brand") query = query.Where(c => c.ParentId != null && c.Parent!.ParentId == null);
        else if (level == "series") query = query.Where(c => c.Parent != null && c.Parent.ParentId != null);
        else level = null;
        if (parentId is int selectedParentId)
            query = query.Where(c => c.ParentId == selectedParentId || c.Id == selectedParentId);

        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        pageNumber = Math.Min(pageNumber, totalPages);
        var list = await query
            .OrderBy(c => c.ParentId == null ? c.Name : c.Parent!.ParentId == null ? c.Parent.Name : c.Parent.Parent!.Name)
            .ThenBy(c => c.ParentId == null || c.Parent!.ParentId == null ? "" : c.Parent.Name)
            .ThenBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(c => new AdminCategoryRow
            {
                Category = c,
                Depth = c.ParentId == null ? 0 : c.Parent!.ParentId == null ? 1 : 2,
                Path = c.ParentId == null ? c.Name : c.Parent!.ParentId == null ? c.Parent.Name + " \u203A " + c.Name : c.Parent.Parent!.Name + " \u203A " + c.Parent.Name + " \u203A " + c.Name,
                ChildCount = c.Children.Count,
                ProductCount = c.Products.Count,
                LevelLabel = c.ParentId == null ? "Category" : c.Parent!.ParentId == null ? "Brand" : "Series"
            }).ToListAsync();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Level = level;
        ViewBag.ParentId = parentId;
        ViewBag.TotalCategories = await _context.Categories.CountAsync();
        ViewBag.RootCount = await _context.Categories.CountAsync(c => c.ParentId == null);
        ViewBag.BrandCount = await _context.Categories.CountAsync(c => c.ParentId != null && c.Parent!.ParentId == null);
        ViewBag.SeriesCount = await _context.Categories.CountAsync(c => c.Parent != null && c.Parent.ParentId != null);
        ViewBag.ActiveCategories = await _context.Categories.CountAsync(c => c.IsActive);
        ViewBag.ParentFilterOptions = await _context.Categories.AsNoTracking()
            .Include(c => c.Parent)!.ThenInclude(p => p!.Parent)
            .Where(c => c.ParentId == null || c.Parent!.ParentId == null)
            .OrderBy(c => c.ParentId == null ? c.Name : c.Parent!.Name).ThenBy(c => c.Name)
            .Select(c => new { c.Id, Path = c.ParentId == null ? c.Name : c.Parent!.Name + " \u203A " + c.Name, Level = c.ParentId == null ? "Category" : "Brand" })
            .ToListAsync();
        ViewBag.Pagination = new PaginationInfo { PageNumber = pageNumber, PageSize = pageSize, TotalItems = totalItems };
        return View(list);
    }
    [HttpGet]
    public async Task<IActionResult> Create(int? parentId)
    {
        var model = new Category { IsActive = true, ParentId = parentId };
        await LoadParentOptions();
        ViewBag.SuggestedLevel = await DescribeParentLevelAsync(parentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,IsActive,ParentId")] Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;
        category.Description = string.IsNullOrWhiteSpace(category.Description)
            ? null
            : category.Description.Trim();

        await ValidateCategoryAsync(category);
        if (!ModelState.IsValid)
        {
            await LoadParentOptions();
            ViewBag.SuggestedLevel = await DescribeParentLevelAsync(category.ParentId);
            return View(category);
        }

        category.CreatedAt = DateTime.UtcNow;
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = $"{await LevelNameAsync(category.ParentId)} \"{category.Name}\" created.";
        return RedirectToAction(nameof(Index), new { parentId = category.ParentId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, string? search, string? status, string? level, int? parentId, int pageNumber = 1)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.FindAsync(id.Value);
        if (category is null) return NotFound();
        await LoadParentOptions(category.Id);
        ViewBag.SuggestedLevel = await DescribeParentLevelAsync(category.ParentId);
        ViewBag.ChildCount = await _context.Categories.CountAsync(c => c.ParentId == category.Id);
        ViewBag.ProductCount = await _context.Products.CountAsync(p => p.CategoryId == category.Id);
        ViewBag.CanAddChild = await CanAddChildAsync(category);
        ViewBag.ReturnSearch = search;
        ViewBag.ReturnStatus = status;
        ViewBag.ReturnLevel = level;
        ViewBag.ReturnParentId = parentId;
        ViewBag.ReturnPageNumber = pageNumber;
        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Description,IsActive,ParentId")] Category category,
        string? returnSearch = null,
        string? returnStatus = null,
        string? returnLevel = null,
        int? returnParentId = null,
        int returnPageNumber = 1)
    {
        if (id != category.Id) return BadRequest();

        category.Name = category.Name?.Trim() ?? string.Empty;
        category.Description = string.IsNullOrWhiteSpace(category.Description)
            ? null
            : category.Description.Trim();

        await ValidateCategoryAsync(category, id);
        if (!ModelState.IsValid)
        {
            await LoadParentOptions(id);
            ViewBag.SuggestedLevel = await DescribeParentLevelAsync(category.ParentId);
            ViewBag.ChildCount = await _context.Categories.CountAsync(c => c.ParentId == id);
            ViewBag.ProductCount = await _context.Products.CountAsync(p => p.CategoryId == id);
            ViewBag.ReturnSearch = returnSearch;
            ViewBag.ReturnStatus = returnStatus;
            ViewBag.ReturnLevel = returnLevel;
            ViewBag.ReturnParentId = returnParentId;
            ViewBag.ReturnPageNumber = returnPageNumber;
            return View(category);
        }

        var existing = await _context.Categories.FindAsync(id);
        if (existing is null) return NotFound();

        existing.Name = category.Name;
        existing.Description = category.Description;
        existing.IsActive = category.IsActive;
        existing.ParentId = category.ParentId;
        await _context.SaveChangesAsync();

        TempData["AdminSuccess"] = $"\"{existing.Name}\" updated.";
        return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, level = returnLevel, parentId = returnParentId, pageNumber = returnPageNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null) return NotFound();

        category.IsActive = !category.IsActive;
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = $"\"{category.Name}\" is now {(category.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Parent)!
                .ThenInclude(p => p!.Parent)
            .FirstOrDefaultAsync(c => c.Id == id.Value);
        if (category is null) return NotFound();

        ViewBag.ProductCount = await _context.Products.CountAsync(p => p.CategoryId == category.Id);
        ViewBag.ChildCount = await _context.Categories.CountAsync(c => c.ParentId == category.Id);
        ViewBag.Path = await BuildPathAsync(category.Id);
        return View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, string? returnSearch, string? returnStatus, string? returnLevel, int? returnParentId, int returnPageNumber = 1)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null) return NotFound();

        var productCount = await _context.Products.CountAsync(p => p.CategoryId == id);
        if (productCount > 0)
        {
            TempData["AdminError"] = $"This item is used by {productCount} product(s). Deactivate it instead.";
            return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, level = returnLevel, parentId = returnParentId, pageNumber = returnPageNumber });
        }

        var childCount = await _context.Categories.CountAsync(c => c.ParentId == id);
        if (childCount > 0)
        {
            TempData["AdminError"] = $"This item has {childCount} subcategor(y/ies). Remove or reassign them first.";
            return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, level = returnLevel, parentId = returnParentId, pageNumber = returnPageNumber });
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Category deleted.";
        return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, level = returnLevel, parentId = returnParentId, pageNumber = returnPageNumber });
    }

    /// <summary>JSON: children of a category (brands under root, or series under brand).</summary>
    [HttpGet]
    public async Task<IActionResult> Children(int? parentId)
    {
        var items = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentId == parentId)
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.ParentId })
            .ToListAsync();

        return Json(items);
    }

    /// <summary>Full tree for admin cascading pickers.</summary>
    [HttpGet]
    public async Task<IActionResult> Tree()
    {
        var all = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.ParentId })
            .ToListAsync();

        var roots = all.Where(c => c.ParentId == null).Select(root => new
        {
            root.Id,
            root.Name,
            Brands = all.Where(b => b.ParentId == root.Id).Select(brand => new
            {
                brand.Id,
                brand.Name,
                Series = all.Where(s => s.ParentId == brand.Id)
                    .Select(s => new { s.Id, s.Name })
                    .ToList()
            }).ToList()
        }).ToList();

        return Json(roots);
    }

    private async Task LoadParentOptions(int? excludeId = null)
    {
        var all = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .Where(c => c.IsActive || (excludeId.HasValue && c.Id == excludeId))
            .ToListAsync();

        var byId = all.ToDictionary(c => c.Id);
        int Depth(Category c)
        {
            var d = 0;
            var cur = c;
            while (cur.ParentId is int pid && byId.TryGetValue(pid, out var p))
            {
                d++;
                cur = p;
                if (d > 8) break;
            }
            return d;
        }

        // Parents can only be roots or brands (depth 0/1). Exclude self + descendants.
        var forbidden = new HashSet<int>();
        if (excludeId is int ex)
        {
            forbidden.Add(ex);
            var queue = new Queue<int>();
            queue.Enqueue(ex);
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                foreach (var child in all.Where(c => c.ParentId == id))
                {
                    if (forbidden.Add(child.Id))
                        queue.Enqueue(child.Id);
                }
            }
        }

        var candidates = all
            .Where(c => Depth(c) < 2 && !forbidden.Contains(c.Id))
            .OrderBy(c =>
            {
                if (c.ParentId is int pid && byId.TryGetValue(pid, out var p))
                    return $"{p.Name} › {c.Name}";
                return c.Name;
            }, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ViewBag.ParentCategories = candidates;
        ViewBag.ParentDepth = candidates.ToDictionary(c => c.Id, Depth);
    }

    private async Task ValidateCategoryAsync(Category category, int? excludeId = null)
    {
        if (string.IsNullOrWhiteSpace(category.Name))
            ModelState.AddModelError(nameof(Category.Name), "Name is required.");

        if (category.ParentId.HasValue)
        {
            if (excludeId.HasValue && category.ParentId == excludeId.Value)
            {
                ModelState.AddModelError(nameof(Category.ParentId), "An item cannot be its own parent.");
            }
            else
            {
                var parent = await _context.Categories
                    .AsNoTracking()
                    .Include(c => c.Parent)
                    .FirstOrDefaultAsync(c => c.Id == category.ParentId.Value);

                if (parent is null)
                {
                    ModelState.AddModelError(nameof(Category.ParentId), "Parent was not found.");
                }
                else if (parent.Parent?.ParentId is not null)
                {
                    ModelState.AddModelError(nameof(Category.ParentId),
                        "Maximum depth is Category → Brand → Series.");
                }
                else if (excludeId.HasValue)
                {
                    // Prevent cycles: parent cannot be a descendant of the edited node.
                    var descendantIds = await CollectDescendantIdsAsync(excludeId.Value);
                    if (descendantIds.Contains(category.ParentId.Value))
                    {
                        ModelState.AddModelError(nameof(Category.ParentId),
                            "Cannot move an item under one of its own subcategories.");
                    }
                }
            }
        }

        var duplicate = await _context.Categories.AnyAsync(c =>
            c.Name == category.Name &&
            c.ParentId == category.ParentId &&
            (!excludeId.HasValue || c.Id != excludeId.Value));

        if (duplicate)
            ModelState.AddModelError(nameof(Category.Name),
                "An item with this name already exists under the same parent.");
    }

    private async Task<HashSet<int>> CollectDescendantIdsAsync(int rootId)
    {
        var all = await _context.Categories
            .AsNoTracking()
            .Select(c => new { c.Id, c.ParentId })
            .ToListAsync();

        var ids = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(rootId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var child in all.Where(c => c.ParentId == current))
            {
                if (ids.Add(child.Id))
                    queue.Enqueue(child.Id);
            }
        }

        return ids;
    }

    private async Task<string> DescribeParentLevelAsync(int? parentId)
    {
        if (parentId is null)
            return "Creating a root Category (e.g. GPU, CPU, Laptops).";

        var parent = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .FirstOrDefaultAsync(c => c.Id == parentId.Value);

        if (parent is null)
            return "Parent not found.";

        if (parent.ParentId is null)
            return $"Creating a Brand under Category “{parent.Name}”.";

        return $"Creating a Series under Brand “{parent.Name}” ({parent.Parent?.Name}).";
    }

    private async Task<string> LevelNameAsync(int? parentId)
    {
        if (parentId is null) return "Category";
        var parent = await _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == parentId.Value);
        if (parent is null) return "Item";
        return parent.ParentId is null ? "Brand" : "Series";
    }

    private async Task<bool> CanAddChildAsync(Category category)
    {
        if (category.ParentId is null)
            return true;

        var parent = await _context.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == category.ParentId.Value);
        // Brand (parent is root) can get series; series cannot.
        return parent?.ParentId is null;
    }

    private async Task<string> BuildPathAsync(int id)
    {
        var all = await _context.Categories.AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.ParentId })
            .ToListAsync();
        var byId = all.ToDictionary(c => c.Id);
        if (!byId.TryGetValue(id, out var cur))
            return "";

        var parts = new List<string> { cur.Name };
        while (cur.ParentId is int pid && byId.TryGetValue(pid, out var parent))
        {
            parts.Insert(0, parent.Name);
            cur = parent;
        }

        return string.Join(" › ", parts);
    }
}

public class AdminCategoryRow
{
    public Category Category { get; init; } = null!;
    public int Depth { get; init; }
    public string Path { get; init; } = "";
    public string LevelLabel { get; init; } = "";
    public int ChildCount { get; init; }
    public int ProductCount { get; init; }
}
