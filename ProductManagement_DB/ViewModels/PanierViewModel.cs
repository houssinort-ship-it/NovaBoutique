using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.ViewModels;

/// <summary>
/// Contenu du panier affiché par la page panier et le mini-panier.
/// <see cref="Total"/> reste le sous-total (compatibilité avec les scripts existants) ;
/// <see cref="GrandTotal"/> ajoute le port et retire la remise éventuelle.
/// </summary>
public class PanierViewModel
{
    public IReadOnlyList<Item> Items { get; set; } = Array.Empty<Item>();

    /// <summary>Sous-total des articles, hors livraison.</summary>
    public float Total { get; set; }

    public int TotalQuantity { get; set; }

    public bool IsEmpty => Items.Count == 0;

    public float Shipping { get; set; }

    public float Discount { get; set; }

    public float GrandTotal { get; set; }

    public string? PromoCode { get; set; }

    public string? PromoMessage { get; set; }

    public bool PromoApplied { get; set; }

    public bool FreeShipping => Total > 0 && Total >= CartPricing.FreeShippingThreshold;

    public float FreeShippingThreshold => CartPricing.FreeShippingThreshold;

    public float ShippingFee => CartPricing.ShippingFee;

    /// <summary>Montant restant pour bénéficier de la livraison offerte.</summary>
    public float RemainingForFreeShipping => Math.Max(0f, CartPricing.FreeShippingThreshold - Total);
}
