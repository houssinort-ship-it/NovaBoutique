using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>
/// Ligne de panier persistée en base pour un utilisateur connecté.
/// Les visiteurs non connectés conservent leur panier en session (voir
/// <see cref="Help.ListeCart"/>) ; les deux sont fusionnés à la connexion.
/// </summary>
public class CartItem
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public int Quantity { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
