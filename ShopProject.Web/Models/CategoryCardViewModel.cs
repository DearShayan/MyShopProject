namespace ShopProject.Web.Models;

public class CategoryCardViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? ImageUrl { get; init; }
    public int ProductCount { get; init; }
}
