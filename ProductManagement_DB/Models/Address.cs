using Microsoft.AspNetCore.Identity;

namespace ProductManagement_DB.Models;

/// <summary>Adresse de livraison enregistrée par un client.</summary>
public class Address
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string AddressLine { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Governorate { get; set; } = string.Empty;

    /// <summary>Une seule adresse par défaut par utilisateur (garanti par le service).</summary>
    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
