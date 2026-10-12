using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReviewsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upsert(int productId, int rating, string comment)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        comment = comment?.Trim() ?? string.Empty;

        if (rating is < 1 or > 5 || string.IsNullOrWhiteSpace(comment) || comment.Length > 1000)
        {
            TempData["ReviewError"] = "Choose a rating from 1 to 5 and enter a review up to 1000 characters.";
            return RedirectToReviews(productId);
        }

        var productExists = await _context.Products
            .AsNoTracking()
            .AnyAsync(p =>
                p.Id == productId &&
                p.IsActive &&
                p.Category != null &&
                p.Category.IsActive);
        if (!productExists) return NotFound();

        var purchased = await _context.OrderItems.AnyAsync(i =>
            i.ProductId == productId &&
            i.Order != null &&
            i.Order.ApplicationUserId == userId &&
            i.Order.Status != OrderStatuses.Cancelled);

        if (!purchased)
        {
            TempData["ReviewError"] = "You can review a product after purchasing it.";
            return RedirectToReviews(productId);
        }

        var review = await _context.ProductReviews
            .FirstOrDefaultAsync(r => r.ProductId == productId && r.ApplicationUserId == userId);

        if (review is null)
        {
            review = new ProductReview
            {
                ProductId = productId,
                ApplicationUserId = userId,
                Rating = rating,
                Comment = comment,
                IsApproved = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.ProductReviews.Add(review);
            TempData["ReviewSuccess"] = "Thanks! Your review was published.";
        }
        else
        {
            review.Rating = rating;
            review.Comment = comment;
            review.IsApproved = true;
            review.CreatedAt = DateTime.UtcNow;
            TempData["ReviewSuccess"] = "Your review was updated.";
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            TempData["ReviewError"] = "This review could not be saved. Please open the product again and try once more.";
        }

        return RedirectToReviews(productId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var review = await _context.ProductReviews
            .FirstOrDefaultAsync(r => r.Id == id && r.ApplicationUserId == userId);

        if (review is not null)
        {
            var productId = review.ProductId;
            _context.ProductReviews.Remove(review);
            await _context.SaveChangesAsync();
            TempData["ReviewSuccess"] = "Your review was deleted.";
            return RedirectToReviews(productId);
        }

        return NotFound();
    }

    private RedirectToActionResult RedirectToReviews(int productId) =>
        RedirectToAction("Details", "Products", new { id = productId }, fragment: "reviews");
}
