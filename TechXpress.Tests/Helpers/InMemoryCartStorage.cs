using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Tests.Helpers;

// Stands in for Session State in unit tests.
public class InMemoryCartStorage : ICartStorage
{
    private Cart _cart = new();

    public Cart Load() => _cart;

    public void Save(Cart cart) => _cart = cart;
}
