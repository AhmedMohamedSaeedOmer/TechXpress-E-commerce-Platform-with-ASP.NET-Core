using System.ComponentModel.DataAnnotations;
using TechXpress.Services.Models;

namespace TechXpress.Web.ViewModels;

// What the form posts.
public class PlaceOrderViewModel
{
    [Required, StringLength(500, MinimumLength = 10,
        ErrorMessage = "Please enter your full shipping address (at least 10 characters).")]
    [Display(Name = "Shipping address")]
    public string ShippingAddress { get; set; } = string.Empty;
}

// What the page shows.
public class CheckoutViewModel
{
    public Cart Cart { get; init; } = new();
    public CartTotals Totals { get; init; } = new();
    public string ShippingAddress { get; init; } = string.Empty;
}

public class PaymentFailedViewModel
{
    public int OrderId { get; init; }
    public string Message { get; init; } = string.Empty;
}
