using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductsController : Controller
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const long MaxRequestBytes = 6 * 1024 * 1024;

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public ProductsController(
        ApplicationDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<IActionResult> Index(string? search, string? status, int? categoryId, int pageNumber = 1)
    {
        const int pageSize = 20;

        var query = _context.Products
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)!
                    .ThenInclude(p => p!.Parent)
            .AsNoTracking()
            .AsQueryable();

        search = search?.Trim();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Description != null &&
                 p.Description.Contains(search)));
        }

        status = status?.ToLowerInvariant();

        switch (status)
        {
            case "active":
                query = query.Where(p => p.IsActive);
                break;

            case "inactive":
                query = query.Where(p => !p.IsActive);
                break;

            case "out":
                query = query.Where(p => p.Stock <= 0);
                break;

            default:
                status = null;
                break;
        }

        if (categoryId is int catId && catId > 0)
        {
            var allCats = await _context.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.ParentId })
                .ToListAsync();
            var ids = new HashSet<int> { catId };
            var queue = new Queue<int>();
            queue.Enqueue(catId);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var child in allCats.Where(c => c.ParentId == current))
                {
                    if (ids.Add(child.Id))
                        queue.Enqueue(child.Id);
                }
            }

            query = query.Where(p => ids.Contains(p.CategoryId));
        }

        // Get total count before pagination
        var totalItems = await query.CountAsync();

        // Apply pagination
        pageNumber = Math.Max(1, pageNumber);
        pageNumber = Math.Min(pageNumber, Math.Max(1, (int)Math.Ceiling(totalItems / 20d)));
        var products = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.CategoryId = categoryId;
        ViewBag.CategoryFilterOptions = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Parent)!
                .ThenInclude(p => p!.Parent)
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewBag.TotalProducts =
            await _context.Products.CountAsync();

        ViewBag.ActiveProducts =
            await _context.Products.CountAsync(p => p.IsActive);

        ViewBag.OutOfStock =
            await _context.Products.CountAsync(p => p.Stock <= 0);

        ViewBag.TotalStock =
            await _context.Products.SumAsync(p => p.Stock);

        // Pagination info
        var pagination = new PaginationInfo
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems
        };
        ViewBag.Pagination = pagination;

        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCategories();

        return View(new Product
        {
            IsActive = true,
            Stock = 0
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Price,ImageUrl,Stock,IsActive,CategoryId")] Product product,
        IFormFile? imageFile)
    {
        product.Name = product.Name?.Trim() ?? string.Empty;
        product.Description = string.IsNullOrWhiteSpace(product.Description)
            ? null
            : product.Description.Trim();
        product.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
            ? null
            : product.ImageUrl.Trim();

        if (product.CategoryId <= 0 ||
            !await _context.Categories.AnyAsync(c =>
                c.Id == product.CategoryId &&
                c.IsActive))
        {
            ModelState.AddModelError(
                nameof(Product.CategoryId),
                "Please select a valid active category.");
        }

        ValidateImageUrl(product.ImageUrl);

        if (imageFile is not null && imageFile.Length > 0)
        {
            await ValidateImageFileAsync(imageFile);
        }

        if (!ModelState.IsValid)
        {
            await LoadCategories(product.CategoryId);
            return View(product);
        }

        string? newImageUrl = null;

        try
        {
            newImageUrl = await SaveImageAsync(imageFile);

            if (!string.IsNullOrWhiteSpace(newImageUrl))
            {
                // Uploaded file takes priority over an external URL.
                product.ImageUrl = newImageUrl;
            }

            product.CreatedAt = DateTime.UtcNow;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();
        }
        catch
        {
            DeleteManagedImage(newImageUrl);
            throw;
        }

        TempData["AdminSuccess"] = "Product created successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, string? search, string? status, int? categoryId, int pageNumber = 1)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products.FindAsync(id.Value);

        if (product is null)
            return NotFound();

        await LoadCategories(product.CategoryId);
        ViewBag.ReturnSearch = search;
        ViewBag.ReturnStatus = status;
        ViewBag.ReturnCategoryId = categoryId;
        ViewBag.ReturnPageNumber = pageNumber;

        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Description,Price,ImageUrl,Stock,IsActive,CategoryId")] Product product,
        IFormFile? imageFile,
        bool removeImage = false,
        string? returnSearch = null,
        string? returnStatus = null,
        int? returnCategoryId = null,
        int returnPageNumber = 1)
    {
        if (id != product.Id)
            return BadRequest();

        var existingProduct = await _context.Products.FindAsync(id);

        if (existingProduct is null)
            return NotFound();

        product.Name = product.Name?.Trim() ?? string.Empty;
        product.Description = string.IsNullOrWhiteSpace(product.Description)
            ? null
            : product.Description.Trim();
        product.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
            ? null
            : product.ImageUrl.Trim();

        if (product.CategoryId <= 0 ||
            !await _context.Categories.AnyAsync(c =>
                c.Id == product.CategoryId &&
                (!product.IsActive || c.IsActive)))
        {
            ModelState.AddModelError(
                nameof(Product.CategoryId),
                "Please select a valid category.");
        }

        ValidateImageUrl(product.ImageUrl);

        if (imageFile is not null && imageFile.Length > 0)
        {
            await ValidateImageFileAsync(imageFile);
        }

        if (!ModelState.IsValid)
        {
            await LoadCategories(product.CategoryId);
            ViewBag.ReturnSearch = returnSearch;
            ViewBag.ReturnStatus = returnStatus;
            ViewBag.ReturnCategoryId = returnCategoryId;
            ViewBag.ReturnPageNumber = returnPageNumber;
            return View(product);
        }

        string? newImageUrl = null;
        var oldImageUrl = existingProduct.ImageUrl;

        try
        {
            newImageUrl = await SaveImageAsync(imageFile);

            existingProduct.Name = product.Name;
            existingProduct.Description = product.Description;
            existingProduct.Price = product.Price;
            existingProduct.Stock = product.Stock;
            existingProduct.IsActive = product.IsActive;
            existingProduct.CategoryId = product.CategoryId;

            if (!string.IsNullOrWhiteSpace(newImageUrl))
            {
                // A newly uploaded image always replaces the previous image.
                existingProduct.ImageUrl = newImageUrl;
            }
            else if (removeImage && string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                existingProduct.ImageUrl = null;
            }
            else
            {
                // Keep the existing/local URL or use the explicitly entered external URL.
                existingProduct.ImageUrl = product.ImageUrl;
            }

            await _context.SaveChangesAsync();

            if (!string.Equals(
                    oldImageUrl,
                    existingProduct.ImageUrl,
                    StringComparison.OrdinalIgnoreCase))
            {
                DeleteManagedImage(oldImageUrl);
            }
        }
        catch
        {
            DeleteManagedImage(newImageUrl);
            throw;
        }

        TempData["AdminSuccess"] = "Product updated successfully.";

        return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, categoryId = returnCategoryId, pageNumber = returnPageNumber });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var product = await _context.Products
            .Include(p => p.Category)!
                .ThenInclude(c => c!.Parent)!
                    .ThenInclude(p => p!.Parent)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id.Value);

        if (product is null)
            return NotFound();

        ViewBag.OrderItemCount = await _context.OrderItems
            .CountAsync(i => i.ProductId == product.Id);

        return View(product);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, string? returnSearch, string? returnStatus, int? returnCategoryId, int returnPageNumber = 1)
    {
        var product = await _context.Products.FindAsync(id);

        if (product is null)
            return NotFound();

        var orderItemCount = await _context.OrderItems
            .CountAsync(i => i.ProductId == id);

        if (orderItemCount > 0)
        {
            TempData["AdminError"] =
                "This product cannot be deleted because it exists in order history. Deactivate it instead.";

            return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, categoryId = returnCategoryId, pageNumber = returnPageNumber });
        }

        var imageUrl = product.ImageUrl;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        DeleteManagedImage(imageUrl);

        TempData["AdminSuccess"] = "Product deleted successfully.";

        return RedirectToAction(nameof(Index), new { search = returnSearch, status = returnStatus, categoryId = returnCategoryId, pageNumber = returnPageNumber });
    }

    private void ValidateImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return;

        var value = imageUrl.Trim();
        const string managedPrefix = "/uploads/products/";

        if (value.StartsWith(managedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var fileName = value[managedPrefix.Length..];
            if (!string.IsNullOrWhiteSpace(fileName) &&
                string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) &&
                !fileName.Contains('/') &&
                !fileName.Contains('\\') &&
                !fileName.Contains('?') &&
                !fileName.Contains('#') &&
                !fileName.Contains("..", StringComparison.Ordinal))
            {
                return;
            }
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            ModelState.AddModelError("ImageUrl", "Image URL must be an HTTPS URL or a managed product image path.");
        }
    }

    private async Task ValidateImageFileAsync(IFormFile imageFile)
    {
        if (imageFile.Length > MaxImageBytes)
        {
            ModelState.AddModelError(
                nameof(Product.ImageFile),
                "Image must be 5 MB or smaller.");
            return;
        }

        var extension = Path.GetExtension(imageFile.FileName);

        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedImageExtensions.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(Product.ImageFile),
                "Only JPG, JPEG, PNG and WEBP images are allowed.");
            return;
        }

        if (!await HasValidImageSignatureAsync(imageFile, extension))
        {
            ModelState.AddModelError(
                nameof(Product.ImageFile),
                "The selected file is not a valid image.");
        }
    }

    private static async Task<bool> HasValidImageSignatureAsync(
        IFormFile file,
        string extension)
    {
        await using var stream = file.OpenReadStream();

        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => await StartsWithAsync(
                stream,
                new byte[] { 0xFF, 0xD8, 0xFF }),

            ".png" => await StartsWithAsync(
                stream,
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),

            ".webp" => await IsWebpAsync(stream),

            _ => false
        };
    }

    private static async Task<bool> StartsWithAsync(
        Stream stream,
        byte[] signature)
    {
        var buffer = new byte[signature.Length];
        var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length));

        if (read != signature.Length)
            return false;

        return buffer.SequenceEqual(signature);
    }

    private static async Task<bool> IsWebpAsync(Stream stream)
    {
        var buffer = new byte[12];
        var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length));

        if (read != buffer.Length)
            return false;

        return buffer.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
               buffer.AsSpan(8, 4).SequenceEqual("WEBP"u8);
    }

    private async Task<string?> SaveImageAsync(IFormFile? imageFile)
    {
        if (imageFile is null || imageFile.Length == 0)
            return null;

        var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
        var uploadDirectory = Path.Combine(
            _environment.WebRootPath,
            "uploads",
            "products");

        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(uploadDirectory, fileName);

        await using var stream = new FileStream(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 64 * 1024,
            useAsync: true);

        await imageFile.CopyToAsync(stream);

        return $"/uploads/products/{fileName}";
    }

    private void DeleteManagedImage(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return;

        const string prefix = "/uploads/products/";

        if (!imageUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = imageUrl[prefix.Length..];

        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..", StringComparison.Ordinal))
        {
            return;
        }

        var physicalPath = Path.Combine(
            _environment.WebRootPath,
            "uploads",
            "products",
            fileName);

        try
        {
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }
        catch (IOException)
        {
            // Image cleanup should never turn a successful database operation into a failed request.
        }
        catch (UnauthorizedAccessException)
        {
            // Image cleanup should never turn a successful database operation into a failed request.
        }
    }

    private async Task LoadCategories(int? selectedCategoryId = null)
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .Include(c => c.Parent)!
                .ThenInclude(p => p!.Parent)
            .Where(c =>
                c.IsActive ||
                (selectedCategoryId.HasValue &&
                 c.Id == selectedCategoryId.Value))
            .ToListAsync();

        var byId = categories.ToDictionary(c => c.Id);
        string PathOf(Category c)
        {
            var parts = new List<string> { c.Name };
            var cur = c;
            while (cur.ParentId is int pid && byId.TryGetValue(pid, out var parent))
            {
                parts.Insert(0, parent.Name);
                cur = parent;
            }
            return string.Join(" › ", parts);
        }

        int DepthOf(Category c)
        {
            var d = 0;
            var cur = c;
            while (cur.ParentId is int pid && byId.TryGetValue(pid, out var parent))
            {
                d++;
                cur = parent;
                if (d > 8) break;
            }
            return d;
        }

        // Prefer series (depth 2), then brands/roots that have no children.
        var childParentIds = categories
            .Where(c => c.ParentId != null)
            .Select(c => c.ParentId!.Value)
            .ToHashSet();

        var assignable = categories
            .Where(c => DepthOf(c) == 2 || !childParentIds.Contains(c.Id))
            .OrderBy(c => PathOf(c), StringComparer.OrdinalIgnoreCase)
            .Select(c => new AdminCategoryOption
            {
                Id = c.Id,
                Name = c.Name,
                Path = PathOf(c),
                Depth = DepthOf(c)
            })
            .ToList();

        // Tree for cascading Category → Brand → Series pickers
        var roots = categories
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.Name)
            .Select(root => new
            {
                root.Id,
                root.Name,
                Brands = categories
                    .Where(b => b.ParentId == root.Id)
                    .OrderBy(b => b.Name)
                    .Select(brand => new
                    {
                        brand.Id,
                        brand.Name,
                        Series = categories
                            .Where(s => s.ParentId == brand.Id)
                            .OrderBy(s => s.Name)
                            .Select(s => new { s.Id, s.Name })
                            .ToList()
                    }).ToList()
            }).ToList();

        int? selectedRoot = null, selectedBrand = null, selectedSeries = null;
        if (selectedCategoryId is int sid && byId.TryGetValue(sid, out var selected))
        {
            var depth = DepthOf(selected);
            if (depth == 0)
            {
                selectedRoot = selected.Id;
            }
            else if (depth == 1)
            {
                selectedBrand = selected.Id;
                selectedRoot = selected.ParentId;
            }
            else
            {
                selectedSeries = selected.Id;
                selectedBrand = selected.ParentId;
                selectedRoot = selected.Parent?.ParentId;
            }
        }

        ViewBag.Categories = assignable;
        ViewBag.SelectedCategoryId = selectedCategoryId;
        ViewBag.CategoryTreeJson = System.Text.Json.JsonSerializer.Serialize(
            roots,
            new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            });
        ViewBag.SelectedRootId = selectedRoot;
        ViewBag.SelectedBrandId = selectedBrand;
        ViewBag.SelectedSeriesId = selectedSeries;
    }
}

public class AdminCategoryOption
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Path { get; init; } = "";
    public int Depth { get; init; }
}


