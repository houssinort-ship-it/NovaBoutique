using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>Demande « Me prévenir du retour » pour un article épuisé.</summary>
public class StockNotification
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public string Email { get; set; } = string.Empty;

    /// <summary>Renseigné si la demande provient d'un client connecté.</summary>
    public string? UserId { get; set; }

    public IdentityUser? User { get; set; }

    public bool IsNotified { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
