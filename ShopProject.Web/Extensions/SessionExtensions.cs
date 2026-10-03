using System.Text.Json;

namespace ShopProject.Web.Extensions;

public static class SessionExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void SetObject<T>(
        this ISession session,
        string key,
        T value)
    {
        session.SetString(key, JsonSerializer.Serialize(value, JsonOptions));
    }

    public static T? GetObject<T>(
        this ISession session,
        string key)
    {
        var value = session.GetString(key);

        if (string.IsNullOrWhiteSpace(value))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(value, JsonOptions);
        }
        catch (JsonException)
        {
            session.Remove(key);
            return default;
        }
    }
}
