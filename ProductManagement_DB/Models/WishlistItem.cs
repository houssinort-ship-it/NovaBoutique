using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>Article ajouté aux favoris par un client.</summary>
public class WishlistItem
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
