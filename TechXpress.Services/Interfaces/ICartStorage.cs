using TechXpress.Services.Models;

namespace TechXpress.Services.Interfaces;

// Where the cart lives. The Web project implements it with Session State (FR11),
// and unit tests can replace it with a simple in-memory fake.
public interface ICartStorage
{
    Cart Load();
    void Save(Cart cart);
}
