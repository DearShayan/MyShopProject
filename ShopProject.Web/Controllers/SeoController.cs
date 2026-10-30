using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;

namespace ShopProject.Web.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public sealed class SeoController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public SeoController(ApplicationDbContext db, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _db = db;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet("/robots.txt")]
    public ContentResult Robots()
    {
        var baseUrl = GetPublicBaseUrl();
        if (baseUrl is null && _environment.IsDevelopment())
            baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}".TrimEnd('/');
        var body = "User-agent: *\nAllow: /\n";
        if (baseUrl is not null) body += $"Sitemap: {baseUrl}/sitemap.xml\n";
        return Content(body, "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        var baseUrl = GetPublicBaseUrl();
        if (baseUrl is null && _environment.IsDevelopment())
            baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}".TrimEnd('/');
        if (baseUrl is null) return StatusCode(StatusCodes.Status503ServiceUnavailable);

        var urls = await _db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive &&
                (p.Category.ParentId == null || (p.Category.Parent != null && p.Category.Parent.IsActive &&
                    (p.Category.Parent.ParentId == null || (p.Category.Parent.Parent != null && p.Category.Parent.Parent.IsActive)))))
            .Select(p => new { p.Id })
            .ToListAsync(cancellationToken);
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new { c.Id, c.ParentId })
            .ToListAsync(cancellationToken);
        var productCategoryIds = await _db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Category != null && p.Category.IsActive &&
                (p.Category.ParentId == null || (p.Category.Parent != null && p.Category.Parent.IsActive &&
                    (p.Category.Parent.ParentId == null || (p.Category.Parent.Parent != null && p.Category.Parent.Parent.IsActive)))))
            .Select(p => p.CategoryId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var categoriesWithProducts = productCategoryIds.ToHashSet();
        var parentById = categories.ToDictionary(c => c.Id, c => c.ParentId);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var entries = new List<XElement> { Entry(baseUrl + "/", ns), Entry(baseUrl + "/Products", ns) };
        foreach (var root in categories.Where(c => c.ParentId is null))
        {
            var rootTree = categories.Where(c => c.Id == root.Id || IsDescendantOf(c.Id, root.Id, parentById)).ToArray();
            if (!rootTree.Any(c => categoriesWithProducts.Contains(c.Id))) continue;
            entries.Add(Entry($"{baseUrl}/Products?categoryId={root.Id}", ns));
            foreach (var brand in categories.Where(c => c.ParentId == root.Id))
            {
                var brandTree = rootTree.Where(c => c.Id == brand.Id || IsDescendantOf(c.Id, brand.Id, parentById)).ToArray();
                if (!brandTree.Any(c => categoriesWithProducts.Contains(c.Id))) continue;
                entries.Add(Entry($"{baseUrl}/Products?categoryId={root.Id}&brandId={brand.Id}", ns));
                foreach (var series in categories.Where(c => c.ParentId == brand.Id))
                {
                    if (categoriesWithProducts.Contains(series.Id))
                        entries.Add(Entry($"{baseUrl}/Products?categoryId={root.Id}&brandId={brand.Id}&seriesId={series.Id}", ns));
                }
            }
        }
        entries.AddRange(urls.Select(p => Entry($"{baseUrl}/Products/Details/{p.Id}", ns)));
        var xml = new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement(ns + "urlset", entries));
        return Content(xml.ToString(SaveOptions.DisableFormatting), "application/xml; charset=utf-8");
    }

    private string? GetPublicBaseUrl()
    {
        var value = _configuration["Seo:PublicBaseUrl"]?.Trim().TrimEnd('/');
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
               uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment) ? uri.GetLeftPart(UriPartial.Authority) : null;
    }

    private static XElement Entry(string location, XNamespace ns) => new(ns + "url", new XElement(ns + "loc", location));

    private static bool IsDescendantOf(int candidateId, int ancestorId, IReadOnlyDictionary<int, int?> parents)
    {
        if (!parents.TryGetValue(candidateId, out var parentId)) return false;
        while (parentId is int id)
        {
            if (id == ancestorId) return true;
            if (!parents.TryGetValue(id, out parentId)) return false;
        }
        return false;
    }
}
