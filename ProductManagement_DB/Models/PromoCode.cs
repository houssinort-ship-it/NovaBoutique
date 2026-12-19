using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.Models;

/// <summary>Nature de la remise accordée par un code promotionnel.</summary>
public enum PromoType
{
    /// <summary>Pourcentage du sous-total (valeur 10 = 10 %).</summary>
    Percentage = 1,

    /// <summary>Montant fixe retiré du sous-total (valeur 20 = 20 TND).</summary>
    FixedAmount = 2
}

/// <summary>
/// Code promotionnel appliqué au panier.
/// Le suivi des usages (limite globale / par client) sera branché en Phase 6 ;
/// les colonnes existent déjà pour éviter une migration ultérieure.
/// </summary>
public class PromoCode
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le code est obligatoire.")]
    [StringLength(40, ErrorMessage = "Le code ne peut pas dépasser 40 caractères.")]
    [Display(Name = "Code")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Type de remise")]
    public PromoType Type { get; set; } = PromoType.Percentage;

    [Range(0.01, 1000000, ErrorMessage = "La valeur de la remise doit être positive.")]
    [Display(Name = "Valeur")]
    public float Value { get; set; }

    [Range(0, 1000000, ErrorMessage = "Le minimum de commande ne peut pas être négatif.")]
    [Display(Name = "Commande minimum (TND)")]
    public float MinOrderAmount { get; set; }

    [Display(Name = "Début")]
    public DateTime? StartsAt { get; set; }

    [Display(Name = "Fin")]
    public DateTime? EndsAt { get; set; }

    /// <summary>Nombre total d'utilisations autorisées (<c>null</c> = illimité). Phase 6.</summary>
    [Display(Name = "Limite d'utilisation")]
    public int? UsageLimit { get; set; }

    /// <summary>Nombre d'utilisations par client (<c>null</c> = illimité). Phase 6.</summary>
    [Display(Name = "Limite par client")]
    public int? PerUserLimit { get; set; }

    [Display(Name = "Actif")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
