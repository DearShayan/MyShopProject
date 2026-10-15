namespace ShopProject.Web.Models;

public class MegaMenuViewModel
{
    public IReadOnlyList<MegaMenuRoot> Roots { get; init; } = Array.Empty<MegaMenuRoot>();
}

public class MegaMenuRoot
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<MegaMenuBrand> Brands { get; init; } = Array.Empty<MegaMenuBrand>();
}

public class MegaMenuBrand
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int ItemCount { get; init; }
    public IReadOnlyList<MegaMenuSeriesGroup> SeriesGroups { get; init; } = Array.Empty<MegaMenuSeriesGroup>();
    public IReadOnlyList<MegaMenuLeaf> DirectProducts { get; init; } = Array.Empty<MegaMenuLeaf>();
}

public class MegaMenuSeriesGroup
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<MegaMenuLeaf> Products { get; init; } = Array.Empty<MegaMenuLeaf>();
}

public class MegaMenuLeaf
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Kind { get; init; } = "product"; // series | product
}
