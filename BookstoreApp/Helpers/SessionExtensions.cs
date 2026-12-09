using System.Text.Json;
namespace BookstoreApp.Helpers;

public static class SessionExtensions
{
    public static T? GetObject<T>(this ISession s, string key)
    {
        var json = s.GetString(key);
        return json == null ? default : JsonSerializer.Deserialize<T>(json);
    }
    public static void SetObject<T>(this ISession s, string key, T value) => s.SetString(key, JsonSerializer.Serialize(value));
}
