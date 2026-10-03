namespace ShopProject.Web.Models;

public class HomeViewModel
{
    public IReadOnlyList<Product> FeaturedProducts { get; init; } =
        Array.Empty<Product>();

    public IReadOnlyList<Category> Categories { get; init; } =
        Array.Empty<Category>();
}
