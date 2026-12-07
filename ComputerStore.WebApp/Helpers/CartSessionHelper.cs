using System.Text.Json;

namespace ComputerStore.WebApp.Helpers;

public static class CartSessionHelper
{
    private const string Key = "cart";

    public static Dictionary<int, int> GetCart(ISession session) =>
        JsonSerializer.Deserialize<Dictionary<int, int>>(session.GetString(Key) ?? "{}") ?? new();

    public static void SaveCart(ISession session, Dictionary<int, int> cart) =>
        session.SetString(Key, JsonSerializer.Serialize(cart));

    public static void ClearCart(ISession session) => session.Remove(Key);
}
