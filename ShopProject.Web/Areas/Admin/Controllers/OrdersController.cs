using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(ApplicationDbContext context, ILogger<OrdersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        string? paymentStatus,
        int pageNumber = 1)
    {
        const int pageSize = 20;
        var query = _context.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .AsQueryable();

        // Search
        search = search?.Trim();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var orderIdSearch =
                int.TryParse(search, out var parsedOrderId)
                    ? parsedOrderId
                    : (int?)null;

            query = query.Where(o =>
                o.CustomerName.Contains(search) ||
                o.Email.Contains(search) ||
                (orderIdSearch.HasValue &&
                 o.Id == orderIdSearch.Value));
        }

        // Order status filter
        status = status?.Trim();

        if (!string.IsNullOrWhiteSpace(status) &&
            OrderStatuses.IsValid(status))
        {
            // Normalize BEFORE sending the query to EF Core.
            // This avoids StringComparison.OrdinalIgnoreCase
            // inside an EF Core LINQ expression.
            status = OrderStatuses.Normalize(status);

            query = query.Where(o => o.Status == status);
        }
        else
        {
            status = null;
        }

        // Payment status filter
        paymentStatus = paymentStatus?.Trim();

        if (paymentStatus is
            PaymentStatuses.Paid or
            PaymentStatuses.Pending or
            PaymentStatuses.Failed)
        {
            query = query.Where(o => o.PaymentStatus == paymentStatus);
        }
        else
        {
            paymentStatus = null;
        }

        // ViewBag values
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.PaymentStatus = paymentStatus;

        ViewBag.Statuses = OrderStatuses.All;

        ViewBag.PaymentStatuses = new[]
        {
            PaymentStatuses.Paid,
            PaymentStatuses.Pending,
            PaymentStatuses.Failed
        };

        // Statistics
        ViewBag.TotalOrders =
            await _context.Orders.CountAsync();

        ViewBag.PendingOrders =
            await _context.Orders.CountAsync(
                o => o.Status == OrderStatuses.Pending);

        ViewBag.ShippedOrders =
            await _context.Orders.CountAsync(
                o => o.Status == OrderStatuses.Shipped);

        ViewBag.CancelledOrders =
            await _context.Orders.CountAsync(
                o => o.Status == OrderStatuses.Cancelled);

        ViewBag.Revenue =
            await _context.Orders
                .Where(o => o.Status != OrderStatuses.Cancelled)
                .Select(o => (decimal?)o.Total)
                .SumAsync() ?? 0m;

        // Pagination
        var totalItems = await query.CountAsync();
        pageNumber = Math.Max(1, pageNumber);
        pageNumber = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize)));
        var orders = await query
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Pagination = new PaginationInfo
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems
        };

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, string? search, string? status, string? paymentStatus, int pageNumber = 1)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .ThenInclude(i => i.Product)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
            return NotFound();

        ViewBag.Statuses = OrderStatuses.All;
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.PaymentStatus = paymentStatus;
        ViewBag.PageNumber = pageNumber;

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        string status,
        string? search,
        string? returnStatus,
        string? paymentStatus,
        int pageNumber = 1)
    {
        if (!OrderStatuses.IsValid(status))
        {
            TempData["AdminError"] =
                "Invalid order status.";

            return RedirectToAction(
                nameof(Details),
                new { id, search, status = returnStatus, paymentStatus, pageNumber });
        }

        status = OrderStatuses.Normalize(status);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        try
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null)
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            if (order.Status.Equals(
                    status,
                    StringComparison.OrdinalIgnoreCase))
            {
                await transaction.CommitAsync();

                TempData["AdminSuccess"] =
                    "Order status is already set to this value.";

                return RedirectToAction(
                    nameof(Details),
                new { id, search, status = returnStatus, paymentStatus, pageNumber });
            }

            if (!OrderStatuses.CanTransition(
                    order.Status,
                    status))
            {
                await transaction.RollbackAsync();

                TempData["AdminError"] =
                    $"Order #{order.Id} cannot move from " +
                    $"{order.Status} to {status}.";

                return RedirectToAction(
                    nameof(Details),
                    new { id, search, status = returnStatus, paymentStatus, pageNumber });
            }

            // Cancelled -> restore stock
            if (order.Status != OrderStatuses.Cancelled &&
                status == OrderStatuses.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    var affectedRows =
                        await _context.Products
                            .Where(p =>
                                p.Id == item.ProductId)
                            .ExecuteUpdateAsync(
                                setters => setters.SetProperty(
                                    p => p.Stock,
                                    p => p.Stock + item.Quantity));

                    if (affectedRows != 1)
                    {
                        throw new InvalidOperationException(
                            $"Product {item.ProductId} was not found " +
                            "while restoring stock.");
                    }
                }
            }
            // Cancelled -> active status: consume stock again
            else if (
                order.Status == OrderStatuses.Cancelled &&
                status != OrderStatuses.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    var affectedRows =
                        await _context.Products
                            .Where(p =>
                                p.Id == item.ProductId &&
                                p.IsActive &&
                                p.Stock >= item.Quantity)
                            .ExecuteUpdateAsync(
                                setters => setters.SetProperty(
                                    p => p.Stock,
                                    p => p.Stock - item.Quantity));

                    if (affectedRows != 1)
                    {
                        await transaction.RollbackAsync();

                        TempData["AdminError"] =
                            $"Not enough stock to reactivate " +
                            $"order #{order.Id}.";

                        return RedirectToAction(
                            nameof(Details),
                            new { id });
                    }
                }
            }

            order.Status = status;

            // Cash on delivery:
            // Delivered -> Paid
            if (status == OrderStatuses.Delivered &&
                order.PaymentMethod.Equals(
                    PaymentMethods.CashOnDelivery,
                    StringComparison.OrdinalIgnoreCase))
            {
                order.PaymentStatus = PaymentStatuses.Paid;
                order.PaymentReference ??=
                    CreateCodReference();
            }

            // Cash on delivery:
            // Pending -> Pending payment
            if (status == OrderStatuses.Pending &&
                order.PaymentMethod.Equals(
                    PaymentMethods.CashOnDelivery,
                    StringComparison.OrdinalIgnoreCase))
            {
                order.PaymentStatus =
                    PaymentStatuses.Pending;

                order.PaymentReference = null;
            }

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["AdminSuccess"] =
                $"Order #{order.Id} status changed to {status}.";
        }
        catch
        {
            await transaction.RollbackAsync();

            TempData["AdminError"] =
                "The order status could not be updated. " +
                "No inventory change was saved.";
        }

        return RedirectToAction(
            nameof(Details),
            new { id, search, status = returnStatus, paymentStatus, pageNumber });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? search, string? status, string? paymentStatus, int pageNumber = 1)
    {
        var order = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            TempData["AdminError"] = "Order not found.";
            _logger.LogWarning("Attempted to delete order {OrderId} but it was not found.", id);
            return RedirectToAction(nameof(Index), new { search, status, paymentStatus, pageNumber });
        }

        try
        {
            // Remove order items first
            _context.OrderItems.RemoveRange(order.Items);

            // Remove the order
            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            // Log the deletion for audit
            _logger.LogInformation("Order {OrderId} deleted by admin {User}. Items removed: {ItemCount}.", order.Id, User?.Identity?.Name ?? "(unknown)", order.Items.Count);

            // Use AdminError flash so it appears in red as a destructive confirmation per admin UX preference
            TempData["AdminError"] = $"Order #{order.Id} has been deleted successfully.";
        }
        catch
        {
            TempData["AdminError"] = "Failed to delete the order. Please try again.";
            _logger.LogError("Failed to delete order {OrderId}", id);
        }

        return RedirectToAction(nameof(Index), new { search, status, paymentStatus, pageNumber });
    }

    private static string CreateCodReference()
    {
        Span<byte> bytes = stackalloc byte[4];

        RandomNumberGenerator.Fill(bytes);

        return "COD-" + Convert.ToHexString(bytes);
    }
}
