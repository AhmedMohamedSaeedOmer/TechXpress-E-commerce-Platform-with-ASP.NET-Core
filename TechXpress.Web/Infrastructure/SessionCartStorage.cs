using System.Text.Json;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Web.Infrastructure;

// Keeps the cart in Session State (FR11).
public class SessionCartStorage : ICartStorage
{
    private const string Key = "TechXpress.Cart";
    private readonly IHttpContextAccessor _http;

    public SessionCartStorage(IHttpContextAccessor http) => _http = http;

    public Cart Load()
    {
        var json = _http.HttpContext?.Session.GetString(Key);
        if (string.IsNullOrEmpty(json)) return new Cart();

        try
        {
            return JsonSerializer.Deserialize<Cart>(json) ?? new Cart();
        }
        catch (JsonException)
        {
            return new Cart();
        }
    }

    public void Save(Cart cart) =>
        _http.HttpContext?.Session.SetString(Key, JsonSerializer.Serialize(cart));
}
