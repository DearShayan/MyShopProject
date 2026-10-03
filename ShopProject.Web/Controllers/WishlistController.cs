using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

[Authorize]
public class WishlistController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public WishlistController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var items = await _context.WishlistItems
            .AsNoTracking()
            .Include(w => w.Product)
            .ThenInclude(p => p!.Category)
            .Where(w => w.ApplicationUserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .ToListAsync();

        return View(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, string? returnUrl = null)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId &&
                                      p.IsActive &&
                                      p.Category != null &&
                                      p.Category.IsActive);

        if (product is null) return NotFound();

        var existing = await _context.WishlistItems
            .FirstOrDefaultAsync(w => w.ApplicationUserId == userId && w.ProductId == productId);

        if (existing is null)
        {
            _context.WishlistItems.Add(new WishlistItem
            {
                ApplicationUserId = userId,
                ProductId = productId,
                CreatedAt = DateTime.UtcNow
            });
            TempData["WishlistSuccess"] = $"{product.Name} added to your wishlist.";
        }
        else
        {
            _context.WishlistItems.Remove(existing);
            TempData["WishlistSuccess"] = $"{product.Name} removed from your wishlist.";
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // A fast double-click / concurrent request can race the unique index.
            _context.ChangeTracker.Clear();
            TempData["WishlistSuccess"] = "That wishlist item was already updated. Please refresh the page.";
        }

        return RedirectToSafeLocal(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var item = await _context.WishlistItems
            .FirstOrDefaultAsync(w => w.ApplicationUserId == userId && w.ProductId == productId);

        if (item is not null)
        {
            _context.WishlistItems.Remove(item);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var items = await _context.WishlistItems
            .Where(w => w.ApplicationUserId == userId)
            .ToListAsync();

        _context.WishlistItems.RemoveRange(items);
        await _context.SaveChangesAsync();
        TempData["WishlistSuccess"] = "Wishlist cleared.";

        return RedirectToAction(nameof(Index));
    }

    private IActionResult RedirectToSafeLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Wishlist");
    }
}
