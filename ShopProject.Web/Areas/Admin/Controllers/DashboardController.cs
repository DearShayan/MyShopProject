using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var orderRevenue = await _context.Orders
            .Where(o => o.Status != OrderStatuses.Cancelled)
            .Select(o => (decimal?)o.Total)
            .SumAsync() ?? 0m;

        var orderCount = await _context.Orders.CountAsync();
        var pendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatuses.Pending);

        var model = new AdminDashboardViewModel
        {
            ProductCount = await _context.Products.CountAsync(),
            ActiveProductCount = await _context.Products.CountAsync(p => p.IsActive),
            LowStockCount = await _context.Products.CountAsync(p => p.Stock > 0 && p.Stock <= 5),
            CategoryCount = await _context.Categories.CountAsync(),
            UserCount = await _context.Users.CountAsync(),
            OrderCount = orderCount,
            PendingOrderCount = pendingOrders,
            ReviewCount = await _context.ProductReviews.CountAsync(),
            PendingReviewCount = await _context.ProductReviews.CountAsync(r => !r.IsApproved),
            Revenue = orderRevenue,
            AverageOrderValue = orderCount == 0 ? 0m : orderRevenue / Math.Max(1, await _context.Orders.CountAsync(o => o.Status != OrderStatuses.Cancelled)),
            RecentOrders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .OrderByDescending(o => o.CreatedAt)
                .Take(8)
                .ToListAsync(),
            TopProducts = await _context.OrderItems
                .Where(i => i.Order != null && i.Order.Status != OrderStatuses.Cancelled)
                .GroupBy(i => i.ProductName)
                .Select(g => new ProductSalesRow
                {
                    ProductName = g.Key,
                    Quantity = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.Total)
                })
                .OrderByDescending(x => x.Revenue)
                .Take(6)
                .ToListAsync()
        };

        return View(model);
    }
}
