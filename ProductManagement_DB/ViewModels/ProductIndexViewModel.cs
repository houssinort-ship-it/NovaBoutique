using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>
/// Vue Index du catalogue : pagination et filtres de recherche avancée.
/// </summary>
public class ProductIndexViewModel : ProduitPaginationViewModel
{
    /// <summary>Terme de recherche (nom de l'article ou de la catégorie).</summary>
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    public float? MinPrice { get; set; }

    public float? MaxPrice { get; set; }

    /// <summary>« all », « available », « low », « out ».</summary>
    public string Availability { get; set; } = "all";

    /// <summary>« name », « name_desc », « price », « price_desc », « stock », « recent ».</summary>
    public string Sort { get; set; } = "name";

    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || CategoryId.HasValue
        || MinPrice.HasValue
        || MaxPrice.HasValue
        || (!string.IsNullOrWhiteSpace(Availability) && Availability != "all");

    /// <summary>Paramètres de requête à conserver dans les liens de pagination.</summary>
    public Dictionary<string, string?> ToRouteValues()
    {
        var values = new Dictionary<string, string?>
        {
            ["categoryId"] = CategoryId?.ToString(),
            ["search"] = string.IsNullOrWhiteSpace(Search) ? null : Search,
            ["minPrice"] = MinPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["maxPrice"] = MaxPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["availability"] = Availability is null or "all" ? null : Availability,
            ["sort"] = Sort is null or "name" ? null : Sort
        };

        return values;
    }
}
