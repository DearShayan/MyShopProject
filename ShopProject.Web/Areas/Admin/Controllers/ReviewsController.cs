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

    public async Task<IActionResult> Index(string? search, string? status, int pageNumber = 1)
    {
        const int pageSize = 20;
        pageNumber = Math.Max(1, pageNumber);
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
        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        pageNumber = Math.Min(pageNumber, totalPages);
        ViewBag.Pagination = new ShopProject.Web.Models.PaginationInfo { PageNumber = pageNumber, PageSize = pageSize, TotalItems = totalItems };

        return View(await query.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleApproval(int id, string? search, string? status, int pageNumber = 1)
    {
        var review = await _context.ProductReviews.FindAsync(id);
        if (review is null) return NotFound();

        review.IsApproved = !review.IsApproved;
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = review.IsApproved ? "Review approved." : "Review hidden.";

        return RedirectToAction(nameof(Index), new { search, status, pageNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? search, string? status, int pageNumber = 1)
    {
        var review = await _context.ProductReviews.FindAsync(id);
        if (review is null) return NotFound();

        _context.ProductReviews.Remove(review);
        await _context.SaveChangesAsync();
        TempData["AdminSuccess"] = "Review deleted.";
        return RedirectToAction(nameof(Index), new { search, status, pageNumber });
    }
}
