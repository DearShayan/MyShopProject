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

    public async Task<IActionResult> Index(string? search, string? status)
    {
        search = search?.Trim();
        status = status?.ToLowerInvariant();
        var query = _context.Categories.Include(c => c.Products).AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || (c.Description != null && c.Description.Contains(search)));

        if (status == "active") query = query.Where(c => c.IsActive);
        else if (status == "inactive") query = query.Where(c => !c.IsActive);
        else status = null;

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.TotalCategories = await _context.Categories.CountAsync();
        ViewBag.ActiveCategories = await _context.Categories.CountAsync(c => c.IsActive);
        ViewBag.InactiveCategories = await _context.Categories.CountAsync(c => !c.IsActive);
        ViewBag.WithDescription = await _context.Categories.CountAsync(c => c.Description != null && c.Description != "");
        return View(await query.OrderBy(c => c.Name).ToListAsync());
    }

    [HttpGet] public IActionResult Create() => View(new Category { IsActive = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,IsActive")] Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;
        category.Description = string.IsNullOrWhiteSpace(category.Description) ? null : category.Description.Trim();
        if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        if (!ModelState.IsValid) return View(category);
        category.CreatedAt = DateTime.UtcNow;
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Category created successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.FindAsync(id.Value);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Description,IsActive")] Category category)
    {
        if (id != category.Id) return BadRequest();
        category.Name = category.Name?.Trim() ?? string.Empty;
        category.Description = string.IsNullOrWhiteSpace(category.Description) ? null : category.Description.Trim();
        if (await _context.Categories.AnyAsync(c => c.Id != id && c.Name == category.Name))
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");
        if (!ModelState.IsValid) return View(category);
        var existing = await _context.Categories.FindAsync(id);
        if (existing is null) return NotFound();
        existing.Name = category.Name;
        existing.Description = category.Description;
        existing.IsActive = category.IsActive;
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Category updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id.Value);
        if (category is null) return NotFound();
        ViewBag.ProductCount = await _context.Products.CountAsync(p => p.CategoryId == category.Id);
        return View(category);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category is null) return NotFound();
        var productCount = await _context.Products.CountAsync(p => p.CategoryId == id);
        if (productCount > 0)
        {
            TempData["AdminError"] = $"This category is used by {productCount} product(s). Deactivate it instead.";
            return RedirectToAction(nameof(Index));
        }
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Category deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
