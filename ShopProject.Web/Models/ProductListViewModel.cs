namespace ShopProject.Web.Models;

public class ProductListViewModel
{
    public IReadOnlyList<Product> Products { get; init; } = Array.Empty<Product>();
    public IReadOnlyList<Category> RootCategories { get; init; } = Array.Empty<Category>();
    public IReadOnlyList<Category> BrandCategories { get; init; } = Array.Empty<Category>();
    public IReadOnlyList<Category> SeriesCategories { get; init; } = Array.Empty<Category>();
    public IReadOnlyDictionary<int, IReadOnlyList<BrandOption>> BrandsByCategory { get; init; }
        = new Dictionary<int, IReadOnlyList<BrandOption>>();
    public IReadOnlyDictionary<int, IReadOnlyList<BrandOption>> SeriesByBrand { get; init; }
        = new Dictionary<int, IReadOnlyList<BrandOption>>();
    public IReadOnlySet<int> WishlistedProductIds { get; init; } = new HashSet<int>();

    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public int? BrandId { get; init; }
    public int? SeriesId { get; init; }
    public string Sort { get; init; } = "newest";
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
}

public sealed class BrandOption
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}
