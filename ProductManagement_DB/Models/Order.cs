using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>
/// Commande passée depuis le panier.
/// Le nom, le prix et le numéro d'article sont figés dans <see cref="OrderItem"/> au moment de l'achat.
/// </summary>
public class Order
{
    public int Id { get; set; }

    /// <summary>Numéro lisible unique, ex. <c>NOVA-2026-000123</c> (nullable pour les commandes historiques).</summary>
    [StringLength(30)]
    public string? OrderNumber { get; set; }

    [Required]
    [StringLength(120)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(180)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [StringLength(120)]
    public string City { get; set; } = string.Empty;

    [StringLength(120)]
    public string Governorate { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    [StringLength(40)]
    public string? PaymentMethod { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    /// <summary>Somme des lignes, hors livraison et hors remise.</summary>
    public float Subtotal { get; set; }

    public float ShippingFee { get; set; }

    public float DiscountAmount { get; set; }

    [StringLength(40)]
    public string? PromoCode { get; set; }

    public float TotalAmount { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public DateTime? StatusUpdatedAt { get; set; }

    [StringLength(450)]
    public string? UserId { get; set; }

    public IdentityUser? User { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}
