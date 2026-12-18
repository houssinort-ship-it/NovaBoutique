using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>
/// Commande passée depuis le panier.
/// </summary>
public class Order
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(180)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [StringLength(40)]
    public string? PaymentMethod { get; set; }

    public float TotalAmount { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    [StringLength(450)]
    public string? UserId { get; set; }

    public IdentityUser? User { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
