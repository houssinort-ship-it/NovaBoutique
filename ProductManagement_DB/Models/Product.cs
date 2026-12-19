using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductManagement_DB.Models;

/// <summary>
/// Article du catalogue.
/// </summary>
public class Product
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Le nom de l'article est obligatoire.")]
    [StringLength(50, MinimumLength = 5, ErrorMessage = "Le nom doit contenir entre 5 et 50 caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0, 999999, ErrorMessage = "Le prix doit être compris entre 0 et 999999.")]
    [Display(Name = "Prix en dinar :")]
    public float Price { get; set; }

    [Required(ErrorMessage = "La quantité est obligatoire.")]
    [Range(0, int.MaxValue, ErrorMessage = "La quantité ne peut pas être négative.")]
    [Display(Name = "Quantité en unité :")]
    public int QteStock { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Le seuil d'alerte ne peut pas être négatif.")]
    [Display(Name = "Seuil d'alerte stock :")]
    public int StockAlertThreshold { get; set; } = 5;

    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Image :")]
    [StringLength(260)]
    public string? Image { get; set; }

    /// <summary>Adresse lisible de la fiche article : /boutique/{slug}.</summary>
    [Display(Name = "Adresse de la fiche")]
    [StringLength(160)]
    public string? Slug { get; set; }

    [Display(Name = "Description")]
    [StringLength(2000)]
    public string? Description { get; set; }

    [Display(Name = "Matière")]
    [StringLength(120)]
    public string? Material { get; set; }

    [Display(Name = "Dimensions")]
    [StringLength(120)]
    public string? Dimensions { get; set; }

    /// <summary>Prix promotionnel (facultatif) ; s'il est renseigné et inférieur au prix, il s'applique.</summary>
    [Range(0, 999999, ErrorMessage = "Le prix promotionnel doit être compris entre 0 et 999999.")]
    [Display(Name = "Prix promotionnel")]
    public float? PromoPrice { get; set; }

    /// <summary>
    /// Note moyenne affichée sur la fiche et le catalogue (0 tant qu'aucun avis).
    /// Elle est recalculée à partir des avis clients (Phase 5) : le catalogue se contente de la lire.
    /// </summary>
    [Range(0, 5, ErrorMessage = "La note doit être comprise entre 0 et 5.")]
    public double RatingAverage { get; set; }

    /// <summary>Nombre d'avis pris en compte dans <see cref="RatingAverage"/>.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Le nombre d'avis ne peut pas être négatif.")]
    public int RatingCount { get; set; }

    /// <summary>Vues supplémentaires de l'article (la première est la photo principale).</summary>
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    /// <summary>Suppression douce : l'article reste en base pour l'audit.</summary>
    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    /// <summary>Nom du fichier de repli lorsque l'article n'a pas de photo.</summary>
    public const string DefaultImage = "noimage.jpg";

    [NotMapped]
    public string ImagePath => string.IsNullOrWhiteSpace(Image) ? DefaultImage : Image;

    [NotMapped]
    public bool IsOutOfStock => QteStock <= 0;

    [NotMapped]
    public bool IsLowStock => QteStock > 0 && QteStock <= StockAlertThreshold;

    [NotMapped]
    public bool IsAvailable => QteStock > 0;

    /// <summary>Vrai si un prix promotionnel est actif.</summary>
    [NotMapped]
    public bool IsOnPromo => PromoPrice.HasValue && PromoPrice.Value > 0 && PromoPrice.Value < Price;

    /// <summary>Prix réellement facturé (promo si active, sinon prix de base).</summary>
    [NotMapped]
    public float EffectivePrice => IsOnPromo ? PromoPrice!.Value : Price;

    /// <summary>Pourcentage de remise arrondi (ex. 20 pour « -20 % »).</summary>
    [NotMapped]
    public int DiscountPercent => IsOnPromo && Price > 0
        ? (int)Math.Round((1 - (PromoPrice!.Value / Price)) * 100, MidpointRounding.AwayFromZero)
        : 0;

    /// <summary>Vrai seulement si au moins un avis a été laissé.</summary>
    [NotMapped]
    public bool HasRating => RatingCount > 0 && RatingAverage > 0;

    /// <summary>Note arrondie à l'étoile la plus proche, pour l'affichage des étoiles.</summary>
    [NotMapped]
    public int RatingRounded => (int)Math.Round(RatingAverage, MidpointRounding.AwayFromZero);
}
