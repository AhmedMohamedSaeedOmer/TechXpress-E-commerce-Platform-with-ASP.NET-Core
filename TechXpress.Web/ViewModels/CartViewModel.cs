using TechXpress.Services.Models;

namespace TechXpress.Web.ViewModels;

public class CartViewModel
{
    public Cart Cart { get; init; } = new();
    public CartTotals Totals { get; init; } = new();
}
