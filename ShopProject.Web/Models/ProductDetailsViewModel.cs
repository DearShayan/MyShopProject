namespace ShopProject.Web.Models;

public class ProductDetailsViewModel
{
    public Product Product { get; init; } = default!;
    public IReadOnlyList<ProductReview> Reviews { get; init; } = Array.Empty<ProductReview>();
    public IReadOnlyList<Product> RelatedProducts { get; init; } = Array.Empty<Product>();
    public bool IsWishlisted { get; init; }
    public bool CanReview { get; init; }
    public ProductReview? CurrentUserReview { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
}
