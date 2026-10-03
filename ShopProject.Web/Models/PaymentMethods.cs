namespace ShopProject.Web.Models;

public static class PaymentMethods
{
    public const string DemoCard = "DemoCard";
    public const string CashOnDelivery = "CashOnDelivery";

    public static readonly IReadOnlyList<string> All =
    [
        DemoCard,
        CashOnDelivery
    ];

    public static bool IsValid(string? method)
        => !string.IsNullOrWhiteSpace(method) &&
           All.Contains(method, StringComparer.OrdinalIgnoreCase);

    public static string DisplayName(string? method)
    {
        if (string.Equals(method, DemoCard, StringComparison.OrdinalIgnoreCase))
            return "Demo Card Payment";

        if (string.Equals(method, CashOnDelivery, StringComparison.OrdinalIgnoreCase))
            return "Cash on Delivery";

        return string.IsNullOrWhiteSpace(method) ? "Unknown payment" : method;
    }
}
