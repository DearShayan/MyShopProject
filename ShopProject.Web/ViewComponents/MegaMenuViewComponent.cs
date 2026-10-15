using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Data;
using ShopProject.Web.Models;

namespace ShopProject.Web.ViewComponents;

public class MegaMenuViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public MegaMenuViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var preferredOrder = new[]
        {
            "Gaming PCs", "Laptops", "GPU", "CPU", "RAM", "SSD", "Motherboard", "Power", "Cooling"
        };

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .ToListAsync();

        var roots = categories
            .Where(c => c.ParentId == null)
            .OrderBy(c =>
            {
                var index = Array.IndexOf(preferredOrder, c.Name);
                return index < 0 ? 100 + c.Name.Length : index;
            })
            .ThenBy(c => c.Name)
            .ToList();

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.CategoryId })
            .ToListAsync();

        var productsByCategory = products
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        int ProductCountFor(int categoryId)
        {
            var ids = new HashSet<int> { categoryId };
            var queue = new Queue<int>();
            queue.Enqueue(categoryId);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var child in categories.Where(c => c.ParentId == current))
                {
                    if (ids.Add(child.Id))
                        queue.Enqueue(child.Id);
                }
            }

            return ids.Sum(id => productsByCategory.TryGetValue(id, out var list) ? list.Count : 0);
        }

        var model = new MegaMenuViewModel
        {
            Roots = roots.Select(root =>
            {
                var brands = categories
                    .Where(c => c.ParentId == root.Id)
                    .OrderBy(c => c.Name)
                    .Select(brand =>
                    {
                        var series = categories
                            .Where(c => c.ParentId == brand.Id)
                            .OrderBy(c => c.Name)
                            .ToList();

                        var seriesGroups = series.Select(s => new MegaMenuSeriesGroup
                        {
                            Id = s.Id,
                            Name = s.Name,
                            Products = productsByCategory.TryGetValue(s.Id, out var seriesProducts)
                                ? seriesProducts.Select(p => new MegaMenuLeaf
                                {
                                    Id = p.Id,
                                    Name = p.Name,
                                    Kind = "product"
                                }).ToList()
                                : new List<MegaMenuLeaf>()
                        }).ToList();

                        var directProducts = productsByCategory.TryGetValue(brand.Id, out var brandProducts)
                            ? brandProducts.Select(p => new MegaMenuLeaf
                            {
                                Id = p.Id,
                                Name = p.Name,
                                Kind = "product"
                            }).ToList()
                            : new List<MegaMenuLeaf>();

                        return new MegaMenuBrand
                        {
                            Id = brand.Id,
                            Name = brand.Name,
                            ItemCount = ProductCountFor(brand.Id),
                            SeriesGroups = seriesGroups,
                            DirectProducts = directProducts
                        };
                    })
                    .ToList();

                return new MegaMenuRoot
                {
                    Id = root.Id,
                    Name = root.Name,
                    Brands = brands
                };
            }).ToList()
        };

        return View(model);
    }
}
