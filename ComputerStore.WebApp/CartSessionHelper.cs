using System.Text.Json;
namespace ComputerStore.WebApp;
public static class CartSessionHelper { const string Key="cart"; public static Dictionary<int,int> Get(ISession session)=>JsonSerializer.Deserialize<Dictionary<int,int>>(session.GetString(Key)??"{}")??new(); public static void Set(ISession session,Dictionary<int,int> cart)=>session.SetString(Key,JsonSerializer.Serialize(cart)); }
