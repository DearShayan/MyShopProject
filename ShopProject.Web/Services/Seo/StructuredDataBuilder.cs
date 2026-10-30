using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShopProject.Web.Models;

namespace ShopProject.Web.Services.Seo;

public static class StructuredDataBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Default,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string? GetPublicBaseUrl(IConfiguration configuration)
    {
        var value = configuration["Seo:PublicBaseUrl"]?.Trim().TrimEnd('/');
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
               uri.AbsolutePath == "/" && string.IsNullOrEmpty(uri.UserInfo) &&
               string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
            ? uri.GetLeftPart(UriPartial.Authority)
            : null;
    }

    public static string Serialize(object value) => JsonSerializer.Serialize(value, JsonOptions);

    public static string? GetCurrentCurrencyCode()
    {
        try
        {
            var code = new RegionInfo(CultureInfo.CurrentCulture.Name).ISOCurrencySymbol;
            return code.Length == 3 ? code : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static object CreateStoreGraph(string baseUrl)
    {
        var organizationId = baseUrl + "/#organization";
        var websiteId = baseUrl + "/#website";
        return new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["@type"] = "Organization",
                    ["@id"] = organizationId,
                    ["name"] = "ShopProject",
                    ["url"] = baseUrl + "/",
                    ["logo"] = baseUrl + "/images/logo.svg"
                },
                new Dictionary<string, object?>
                {
                    ["@type"] = "WebSite",
                    ["@id"] = websiteId,
                    ["name"] = "ShopProject",
                    ["url"] = baseUrl + "/",
                    ["publisher"] = new Dictionary<string, string> { ["@id"] = organizationId },
                    ["potentialAction"] = new Dictionary<string, object>
                    {
                        ["@type"] = "SearchAction",
                        ["target"] = new Dictionary<string, object>
                        {
                            ["@type"] = "EntryPoint",
                            ["urlTemplate"] = baseUrl + "/Products?search={search_term_string}"
                        },
                        ["query-input"] = "required name=search_term_string"
                    }
                }
            }
        };
    }

    public static object CreateBreadcrumb(params (string Name, string Url)[] crumbs) => new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "BreadcrumbList",
        ["itemListElement"] = crumbs.Select((crumb, index) => new Dictionary<string, object>
        {
            ["@type"] = "ListItem",
            ["position"] = index + 1,
            ["name"] = crumb.Name,
            ["item"] = crumb.Url
        }).ToArray()
    };

    public static object CreateProduct(Product product, string description, string? imageUrl, string productUrl, string? currencyCode, double averageRating, int reviewCount)
    {
        var schema = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Product",
            ["@id"] = productUrl + "#product",
            ["name"] = product.Name,
            ["description"] = description,
            ["category"] = product.Category?.Name
        };
        if (!string.IsNullOrWhiteSpace(imageUrl)) schema["image"] = imageUrl;
        if (!string.IsNullOrWhiteSpace(currencyCode))
        {
            schema["offers"] = new Dictionary<string, object?>
            {
                ["@type"] = "Offer",
                ["url"] = productUrl,
                ["priceCurrency"] = currencyCode,
                ["price"] = product.Price.ToString("0.00", CultureInfo.InvariantCulture),
                ["availability"] = "https://schema.org/" + (product.Stock > 0 ? "InStock" : "OutOfStock")
            };
        }
        if (reviewCount > 0)
        {
            schema["aggregateRating"] = new Dictionary<string, object>
            {
                ["@type"] = "AggregateRating",
                ["ratingValue"] = averageRating.ToString("0.0", CultureInfo.InvariantCulture),
                ["bestRating"] = 5,
                ["worstRating"] = 1,
                ["ratingCount"] = reviewCount
            };
        }
        return schema;
    }

    public static object CreateCollection(string name, string description, string url, IReadOnlyList<Product> products, string baseUrl) => new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@type"] = "CollectionPage",
        ["name"] = name,
        ["description"] = description,
        ["url"] = url,
        ["mainEntity"] = new Dictionary<string, object>
        {
            ["@type"] = "ItemList",
            ["numberOfItems"] = products.Count,
            ["itemListElement"] = products.Select((product, index) => new Dictionary<string, object>
            {
                ["@type"] = "ListItem",
                ["position"] = index + 1,
                ["url"] = baseUrl + "/Products/Details/" + product.Id,
                ["name"] = product.Name
            }).ToArray()
        }
    };

    public static string? AbsoluteImageUrl(string? imagePath, string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(imagePath)) return null;
        if (Uri.TryCreate(imagePath, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttps || absolute.Scheme == Uri.UriSchemeHttp))
            return absolute.AbsoluteUri;
        if (baseUrl is null || imagePath.StartsWith("//", StringComparison.Ordinal)) return null;
        return new Uri(new Uri(baseUrl + "/"), imagePath.TrimStart('/')).AbsoluteUri;
    }
}
