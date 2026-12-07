using System.Text.Json;

namespace ComputerStore.WebApp.Helpers;

public static class CartSessionHelper
{
    private const string Key = "cart";

    public static Dictionary<int, int> Read(ISession session) =>
        JsonSerializer.Deserialize<Dictionary<int, int>>(session.GetString(Key) ?? "{}") ?? new();

    public static void Save(ISession session, Dictionary<int, int> cart) =>
        session.SetString(Key, JsonSerializer.Serialize(cart));

    public static void Clear(ISession session) => session.Remove(Key);
}
