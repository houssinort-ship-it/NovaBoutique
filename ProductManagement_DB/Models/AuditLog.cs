namespace ProductManagement_DB.Models;

/// <summary>Journal d'audit : qui a fait quoi, quand, dans le back-office.</summary>
public class AuditLog
{
    public int Id { get; set; }

    public string? UserId { get; set; }

    public string? UserEmail { get; set; }

    /// <summary>Action réalisée (ex. « Statut de commande modifié »).</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Type d'objet concerné (Commande, Article, Code promo…).</summary>
    public string EntityType { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
