using TechXpress.Services.Common;
using TechXpress.Services.Models;

namespace TechXpress.Services.Interfaces;

public interface ICartService
{
    Cart GetCart();
    int GetItemCount();

    Task<ServiceResult> AddItemAsync(int productId, int quantity = 1);
    Task<ServiceResult> UpdateQuantityAsync(int productId, int quantity);
    void RemoveItem(int productId);
    void Clear();

    CartTotals CalculateTotals();
    CartTotals CalculateTotals(Cart cart);
}
