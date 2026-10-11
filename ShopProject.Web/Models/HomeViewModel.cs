namespace ShopProject.Web.Models;

public class HomeViewModel
{
    public IReadOnlyList<Product> FeaturedProducts { get; init; } =
        Array.Empty<Product>();

    public IReadOnlyList<Product> NewArrivals { get; init; } =
        Array.Empty<Product>();

    public IReadOnlyList<Category> Categories { get; init; } =
        Array.Empty<Category>();

    public IReadOnlyList<CategoryCardViewModel> CategoryCards { get; init; } =
        Array.Empty<CategoryCardViewModel>();

    public int TotalProducts { get; init; }

    public int TotalCategories { get; init; }
}
