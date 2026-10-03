namespace ShopProject.Web.Models;

public class AdminDashboardViewModel
{
    public int ProductCount { get; init; }
    public int ActiveProductCount { get; init; }
    public int LowStockCount { get; init; }
    public int CategoryCount { get; init; }
    public int UserCount { get; init; }
    public int OrderCount { get; init; }
    public int PendingOrderCount { get; init; }
    public int ReviewCount { get; init; }
    public int PendingReviewCount { get; init; }
    public decimal Revenue { get; init; }
    public decimal AverageOrderValue { get; init; }

    public IReadOnlyList<Order> RecentOrders { get; init; } = Array.Empty<Order>();
    public IReadOnlyList<ProductSalesRow> TopProducts { get; init; } = Array.Empty<ProductSalesRow>();
}

public class ProductSalesRow
{
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal Revenue { get; init; }
}
