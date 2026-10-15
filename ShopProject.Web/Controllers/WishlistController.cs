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
            .Include(w => w.Product)!
                .ThenInclude(p => p!.Category)!
                .ThenInclude(c => c!.Parent)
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

        var existing = await _context.WishlistItems
            .FirstOrDefaultAsync(w => w.ApplicationUserId == userId && w.ProductId == productId);

        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null) return NotFound();

        var added = existing is null;
        string message;

        if (added)
        {
            if (!product.IsActive || product.Category is null || !product.Category.IsActive)
                return NotFound();

            _context.WishlistItems.Add(new WishlistItem
            {
                ApplicationUserId = userId,
                ProductId = productId,
                CreatedAt = DateTime.UtcNow
            });
            message = $"{product.Name} saved to wishlist.";
        }
        else
        {
            _context.WishlistItems.Remove(existing!);
            message = $"{product.Name} removed from wishlist.";
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            added = !added;
            message = "Wishlist was already updated.";
        }

        if (IsAjaxRequest())
        {
            return Json(new
            {
                ok = true,
                added,
                productId,
                message
            });
        }

        TempData["WishlistSuccess"] = message;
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

    private bool IsAjaxRequest()
    {
        if (string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            return true;

        var accept = Request.Headers.Accept.ToString();
        return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase);
    }

    private IActionResult RedirectToSafeLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Wishlist");
    }
}
