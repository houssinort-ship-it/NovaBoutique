using ProductManagement_DB.Models.Help;

namespace ProductManagement_DB.ViewModels;

/// <summary>Contenu du panier affiché par les vues <c>Panier/Index</c> et <c>Panier/AddProduct</c>.</summary>
public class PanierViewModel
{
    public IReadOnlyList<Item> Items { get; set; } = Array.Empty<Item>();

    public float Total { get; set; }

    public int TotalQuantity { get; set; }

    public bool IsEmpty => Items.Count == 0;
}
