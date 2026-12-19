using System.Globalization;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>Une vue de l'article dans la galerie de la fiche produit.</summary>
public sealed record ProductGalleryItem(string FileName, string AltText);

/// <summary>Données de la fiche article publique (/boutique/{slug}).</summary>
public sealed class ProductDetailViewModel
{
    public required Product Product { get; init; }

    /// <summary>Photo principale puis vues supplémentaires, sans doublon.</summary>
    public required IReadOnlyList<ProductGalleryItem> Gallery { get; init; }

    public required IReadOnlyList<Product> Related { get; init; }

    public string CanonicalUrl { get; init; } = string.Empty;

    public string ShareUrl { get; init; } = string.Empty;

    /// <summary>Avis approuvés, moyenne et répartition.</summary>
    public ProductReviewsViewModel Reviews { get; set; } = ProductReviewsViewModel.Empty;

    /// <summary>Vrai si l'article est dans les favoris du client connecté.</summary>
    public bool IsInWishlist { get; set; }

    /// <summary>Vrai si le client peut déposer un avis (achat vérifié, pas encore d'avis).</summary>
    public bool CanReview { get; set; }

    public bool HasReviewed { get; set; }

    /// <summary>Articles consultés récemment (cookie), hors article courant.</summary>
    public IReadOnlyList<Product> RecentlyViewed { get; set; } = Array.Empty<Product>();

    private static readonly CultureInfo PriceCulture = CultureInfo.GetCultureInfo("fr-TN");

    public string CategoryName => Product.Category?.CategoryName ?? "Sans catégorie";

    public string PriceText => Product.EffectivePrice.ToString("N3", PriceCulture);

    public bool IsOnPromo => Product.IsOnPromo;

    public int DiscountPercent => Product.DiscountPercent;

    public string? OriginalPriceText => Product.IsOnPromo ? Product.Price.ToString("N3", PriceCulture) : null;

    public bool IsOutOfStock => Product.QteStock <= 0;

    public bool IsLowStock => Product.QteStock > 0 && Product.QteStock <= Product.StockAlertThreshold;

    /// <summary>Quantité maximale commandable : le stock réel, jamais moins de 1 pour l'affichage.</summary>
    public int MaxQuantity => Math.Max(1, Product.QteStock);

    public ProductGalleryItem MainImage => Gallery[0];

    public string StockLabel => IsOutOfStock
        ? "Épuisé"
        : Product.QteStock == 1 ? "Dernier exemplaire" : $"{Product.QteStock} en stock";

    public string Description => string.IsNullOrWhiteSpace(Product.Description)
        ? $"{Product.Name} rejoint la sélection NØVA : une pièce choisie pour ses matières durables et sa ligne sobre, qui traverse les saisons sans se démoder."
        : Product.Description;
}
