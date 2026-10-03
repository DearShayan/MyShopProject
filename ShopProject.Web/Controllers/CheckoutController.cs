using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Extensions;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private const string CartKey = "ShoppingCart";
    private const decimal FreeShippingThreshold = 100m;
    private const decimal ShippingCost = 9.99m;

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await GetFreshCartAsync();
        if (cart.Count == 0)
        {
            TempData["CartError"] = "Your cart is empty or contains unavailable products.";
            return RedirectToAction("Index", "Cart");
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        PopulateCheckoutSummary(cart);
        return View(new CheckoutViewModel
        {
            CustomerName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            PaymentMethod = PaymentMethods.DemoCard
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel input)
    {
        var cart = await GetFreshCartAsync();
        if (cart.Count == 0)
        {
            TempData["CartError"] = "Your cart is empty or contains unavailable products.";
            return RedirectToAction("Index", "Cart");
        }

        input.CustomerName = input.CustomerName?.Trim() ?? string.Empty;
        input.Email = input.Email?.Trim() ?? string.Empty;
        input.Address = input.Address?.Trim() ?? string.Empty;
        input.City = input.City?.Trim() ?? string.Empty;
        input.PostalCode = input.PostalCode?.Trim() ?? string.Empty;
        input.PaymentMethod = PaymentMethods.All.FirstOrDefault(m =>
            m.Equals(input.PaymentMethod?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

        if (!ModelState.IsValid)
        {
            PopulateCheckoutSummary(cart);
            return View(input);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var productIds = cart.Select(x => x.ProductId).Distinct().ToList();
        var products = await _context.Products
            .Where(p => productIds.Contains(p.Id) &&
                        p.IsActive &&
                        p.Category != null &&
                        p.Category.IsActive)
            .ToDictionaryAsync(p => p.Id);

        var subtotal = 0m;
        foreach (var item in cart)
        {
            if (!products.TryGetValue(item.ProductId, out var product) ||
                product.Stock < item.Quantity ||
                item.Quantity <= 0)
            {
                TempData["CartError"] = "The cart changed while you were checking out. Please review it again.";
                return RedirectToAction("Index", "Cart");
            }
            subtotal += product.Price * item.Quantity;
        }

        var shipping = CalculateShipping(subtotal);
        var paymentStatus = string.Equals(input.PaymentMethod, PaymentMethods.DemoCard, StringComparison.OrdinalIgnoreCase)
            ? PaymentStatuses.Paid
            : PaymentStatuses.Pending;
        var paymentReference = paymentStatus == PaymentStatuses.Paid
            ? CreatePaymentReference()
            : null;

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var newOrder = new Order
            {
                ApplicationUserId = user.Id,
                CustomerName = input.CustomerName,
                Email = input.Email,
                Address = input.Address,
                City = input.City,
                PostalCode = input.PostalCode,
                Subtotal = subtotal,
                Shipping = shipping,
                Total = subtotal + shipping,
                Status = OrderStatuses.Pending,
                PaymentMethod = input.PaymentMethod,
                PaymentStatus = paymentStatus,
                PaymentReference = paymentReference,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var item in cart)
            {
                var product = products[item.ProductId];
                var affectedRows = await _context.Products
                    .Where(p => p.Id == product.Id &&
                                p.IsActive &&
                                p.Category != null &&
                                p.Category.IsActive &&
                                p.Stock >= item.Quantity)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Stock, p => p.Stock - item.Quantity));

                if (affectedRows != 1)
                {
                    await transaction.RollbackAsync();
                    TempData["CartError"] = $"There is not enough stock for {product.Name}.";
                    return RedirectToAction("Index", "Cart");
                }

                newOrder.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = item.Quantity,
                    Total = product.Price * item.Quantity
                });
            }

            _context.Orders.Add(newOrder);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            HttpContext.Session.Remove(CartKey);
            return RedirectToAction(nameof(Success), new { id = newOrder.Id });
        }
        catch
        {
            await transaction.RollbackAsync();
            TempData["CartError"] = "We couldn't place your order. Please try again.";
            return RedirectToAction("Index", "Cart");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id && o.ApplicationUserId == user.Id);
        return order is null ? NotFound() : View(order);
    }

    private static decimal CalculateShipping(decimal subtotal) => subtotal >= FreeShippingThreshold ? 0m : ShippingCost;

    private void PopulateCheckoutSummary(List<CartItem> cart)
    {
        var subtotal = cart.Sum(x => x.Total);
        var shipping = CalculateShipping(subtotal);
        ViewBag.Cart = cart;
        ViewBag.Subtotal = subtotal;
        ViewBag.Shipping = shipping;
        ViewBag.Total = subtotal + shipping;
        ViewBag.FreeShippingThreshold = FreeShippingThreshold;
    }

    private static string CreatePaymentReference()
    {
        Span<byte> bytes = stackalloc byte[6];
        RandomNumberGenerator.Fill(bytes);
        return "DEMO-" + Convert.ToHexString(bytes);
    }

    private async Task<List<CartItem>> GetFreshCartAsync()
    {
        var cart = HttpContext.Session.GetObject<List<CartItem>>(CartKey) ?? new List<CartItem>();
        if (cart.Count == 0) return cart;

        var ids = cart.Select(x => x.ProductId).Distinct().ToList();
        var products = await _context.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id) &&
                        p.IsActive &&
                        p.Category != null &&
                        p.Category.IsActive)
            .ToDictionaryAsync(p => p.Id);

        foreach (var item in cart.ToList())
        {
            if (!products.TryGetValue(item.ProductId, out var product) || product.Stock <= 0)
            {
                cart.Remove(item);
                continue;
            }

            item.ProductName = product.Name;
            item.Price = product.Price;
            item.ImageUrl = product.ImageUrl;
            item.Stock = product.Stock;
            item.Quantity = Math.Min(item.Quantity, product.Stock);
            if (item.Quantity <= 0) cart.Remove(item);
        }

        if (cart.Count == 0) HttpContext.Session.Remove(CartKey);
        else HttpContext.Session.SetObject(CartKey, cart);
        return cart;
    }
}
