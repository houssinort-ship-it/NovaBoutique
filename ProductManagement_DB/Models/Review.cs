using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>
/// Avis d'un client sur un article. Publié après modération (IsApproved).
/// Un seul avis par couple article / client, réservé aux acheteurs vérifiés.
/// </summary>
public class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    /// <summary>Note de 1 à 5 étoiles.</summary>
    public int Rating { get; set; }

    public string? Comment { get; set; }

    /// <summary>Vrai une fois validé par un administrateur.</summary>
    public bool IsApproved { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ModeratedAt { get; set; }
}
