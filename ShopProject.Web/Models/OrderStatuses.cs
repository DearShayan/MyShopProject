namespace ShopProject.Web.Models;

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All =
    [
        Pending,
        Processing,
        Shipped,
        Delivered,
        Cancelled
    ];

    public static bool IsValid(string? status)
        => !string.IsNullOrWhiteSpace(status) &&
           All.Contains(status, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string status)
        => All.First(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));

    public static bool CanTransition(string current, string next)
    {
        if (current.Equals(next, StringComparison.OrdinalIgnoreCase))
            return true;

        return current switch
        {
            Pending => next is Processing or Cancelled,
            Processing => next is Shipped or Cancelled,
            Shipped => next is Delivered,
            Delivered => false,
            Cancelled => next is Pending,
            _ => false
        };
    }
}
