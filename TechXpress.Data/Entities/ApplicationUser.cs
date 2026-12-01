using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TechXpress.Data.Entities;


public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Address { get; set; }

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
