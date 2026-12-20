using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Extensions;
using ShopProject.Web.Models;

namespace ShopProject.Web.Controllers;

public class CartController : Controller
{
    private const string CartKey = "ShoppingCart";
    private const int MaxCartItems = 100;

    private readonly ApplicationDbContext _context;

    public CartController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var cart = await RefreshCartAsync();

        return View(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        quantity = Math.Max(quantity, 1);

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == productId &&
                p.IsActive &&
                p.Category != null &&
                p.Category.IsActive);

        if (product is null)
            return NotFound();

        if (product.Stock <= 0)
        {
            TempData["CartError"] = "This product is currently out of stock.";

            return RedirectToAction(
                "Details",
                "Products",
                new { id = productId });
        }

        var cart =
            HttpContext.Session.GetObject<List<CartItem>>(CartKey)
            ?? new List<CartItem>();

        var item = cart.FirstOrDefault(x => x.ProductId == productId);

        if (item is null)
        {
            if (cart.Count >= MaxCartItems)
            {
                TempData["CartError"] = "Your cart has reached the maximum number of distinct items.";
                return RedirectToAction(nameof(Index));
            }

            cart.Add(new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Price = product.Price,
                ImageUrl = product.ImageUrl,
                Quantity = Math.Min(quantity, product.Stock),
                Stock = product.Stock
            });
        }
        else
        {
            item.ProductName = product.Name;
            item.Price = product.Price;
            item.ImageUrl = product.ImageUrl;
            item.Stock = product.Stock;

            var existingQuantity = Math.Max(item.Quantity, 0);
            var desiredQuantity = (long)existingQuantity + quantity;
            item.Quantity = (int)Math.Min(desiredQuantity, product.Stock);
        }

        HttpContext.Session.SetObject(CartKey, cart);

        TempData["CartSuccess"] = $"{product.Name} was added to your cart.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        int productId,
        int quantity)
    {
        var cart =
            HttpContext.Session.GetObject<List<CartItem>>(CartKey)
            ?? new List<CartItem>();

        var item = cart.FirstOrDefault(x => x.ProductId == productId);

        if (item is null)
            return RedirectToAction(nameof(Index));

        if (quantity <= 0)
        {
            cart.Remove(item);
            HttpContext.Session.SetObject(CartKey, cart);

            return RedirectToAction(nameof(Index));
        }

        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == productId &&
                p.IsActive &&
                p.Category != null &&
                p.Category.IsActive);

        if (product is null || product.Stock <= 0)
        {
            cart.Remove(item);
            HttpContext.Session.SetObject(CartKey, cart);

            TempData["CartError"] =
                "This product is no longer available.";

            return RedirectToAction(nameof(Index));
        }

        item.ProductName = product.Name;
        item.Price = product.Price;
        item.ImageUrl = product.ImageUrl;
        item.Stock = product.Stock;
        item.Quantity = Math.Min(quantity, product.Stock);

        HttpContext.Session.SetObject(CartKey, cart);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int productId)
    {
        var cart =
            HttpContext.Session.GetObject<List<CartItem>>(CartKey)
            ?? new List<CartItem>();

        cart.RemoveAll(x => x.ProductId == productId);

        if (cart.Count == 0)
            HttpContext.Session.Remove(CartKey);
        else
            HttpContext.Session.SetObject(CartKey, cart);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        HttpContext.Session.Remove(CartKey);

        return RedirectToAction(nameof(Index));
    }

    private async Task<List<CartItem>> RefreshCartAsync()
    {
        var cart =
            HttpContext.Session.GetObject<List<CartItem>>(CartKey)
            ?? new List<CartItem>();

        if (cart.Count == 0)
            return cart;

        var ids = cart
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id) &&
                        p.IsActive &&
                        p.Category != null &&
                        p.Category.IsActive)
            .ToDictionaryAsync(p => p.Id);

        foreach (var item in cart.ToList())
        {
            if (!products.TryGetValue(item.ProductId, out var product) ||
                product.Stock <= 0)
            {
                cart.Remove(item);
                continue;
            }

            item.ProductName = product.Name;
            item.Price = product.Price;
            item.ImageUrl = product.ImageUrl;
            item.Stock = product.Stock;
            item.Quantity = Math.Min(item.Quantity, product.Stock);

            if (item.Quantity <= 0)
                cart.Remove(item);
        }

        if (cart.Count == 0)
            HttpContext.Session.Remove(CartKey);
        else
            HttpContext.Session.SetObject(CartKey, cart);

        return cart;
    }
}
