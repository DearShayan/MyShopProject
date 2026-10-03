using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, string? status)
    {
        search = search?.Trim();
        status = status?.Trim().ToLowerInvariant();

        var query = _context.ProductReviews
            .AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.ApplicationUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(r =>
                r.Comment.Contains(search) ||
                (r.Product != null && r.Product.Name.Contains(search)) ||
                (r.ApplicationUser != null && r.ApplicationUser.Email != null && r.ApplicationUser.Email.Contains(search)));
        }

        if (status == "approved")
            query = query.Where(r => r.IsApproved);
        else if (status == "hidden")
            query = query.Where(r => !r.IsApproved);
        else
            status = null;

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.TotalReviews = await _context.ProductReviews.CountAsync();
        ViewBag.ApprovedReviews = await _context.ProductReviews.CountAsync(r => r.IsApproved);
        ViewBag.HiddenReviews = await _context.ProductReviews.CountAsync(r => !r.IsApproved);
        ViewBag.AverageRating = await _context.ProductReviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0d;

        return View(await query.OrderByDescending(r => r.CreatedAt).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleApproval(int id, string? search, string? status)
    {
        var review = await _context.ProductReviews.FindAsync(id);
        if (review is null) return NotFound();

        review.IsApproved = !review.IsApproved;
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = review.IsApproved ? "Review approved." : "Review hidden.";

        return RedirectToAction(nameof(Index), new { search, status });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _context.ProductReviews.FindAsync(id);
        if (review is null) return NotFound();

        _context.ProductReviews.Remove(review);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Review deleted.";
        return RedirectToAction(nameof(Index));
    }
}
