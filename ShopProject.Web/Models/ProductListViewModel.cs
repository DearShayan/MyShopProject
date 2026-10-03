namespace ShopProject.Web.Models;

public class ProductListViewModel
{
    public IReadOnlyList<Product> Products { get; init; } = Array.Empty<Product>();
    public IReadOnlyList<Category> Categories { get; init; } = Array.Empty<Category>();
    public IReadOnlySet<int> WishlistedProductIds { get; init; } = new HashSet<int>();

    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public string Sort { get; init; } = "newest";
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
}
