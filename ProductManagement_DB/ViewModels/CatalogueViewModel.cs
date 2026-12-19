using System.Globalization;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>
/// Tout ce qui peut tenir dans l'adresse du catalogue public :
/// /boutique?q=lin&amp;famille=textile&amp;prix_min=100&amp;dispo=stock&amp;tri=prix&amp;page=2
/// </summary>
public sealed class CatalogueQuery
{
    public const int DefaultPageSize = 12;

    /// <summary>Une fiche par page, jamais plus.</summary>
    public int PageSize { get; init; } = DefaultPageSize;

    public string? Search { get; init; }

    /// <summary>Adresse lisible de la famille (« textile »), pas son identifiant.</summary>
    public string? Family { get; init; }

    public float? MinPrice { get; init; }

    public float? MaxPrice { get; init; }

    /// <summary>Note minimale (1 à 5 étoiles), <c>null</c> = pas de filtre.</summary>
    public int? MinRating { get; init; }

    /// <summary>« all », « stock », « faible », « rupture ».</summary>
    public string Availability { get; init; } = "all";

    /// <summary>« recent », « prix », « prix-desc », « nom », « nom-desc », « stock ».</summary>
    public string Sort { get; init; } = "recent";

    public int Page { get; init; } = 1;

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || !string.IsNullOrWhiteSpace(Family)
        || MinPrice.HasValue
        || MaxPrice.HasValue
        || MinRating.HasValue
        || (Availability is not null && Availability != "all");

    /// <summary>Paramètres présents dans l'adresse, sans les valeurs par défaut.</summary>
    public Dictionary<string, string?> ToRouteValues()
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(Search))
        {
            values["q"] = Search.Trim();
        }

        if (!string.IsNullOrWhiteSpace(Family))
        {
            values["famille"] = Family.Trim().ToLowerInvariant();
        }

        if (MinPrice.HasValue)
        {
            values["prix_min"] = MinPrice.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        if (MaxPrice.HasValue)
        {
            values["prix_max"] = MaxPrice.Value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        if (MinRating is >= 1 and <= 5)
        {
            values["note"] = MinRating.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (Availability is not null && Availability != "all")
        {
            values["dispo"] = Availability;
        }

        if (Sort is not null && Sort != "recent")
        {
            values["tri"] = Sort;
        }

        if (Page > 1)
        {
            values["page"] = Page.ToString(CultureInfo.InvariantCulture);
        }

        return values;
    }

    /// <summary>Même recherche avec un paramètre changé (<c>null</c> pour le retirer) ; la pagination repart à 1.</summary>
    public CatalogueQuery With(string key, string? value)
    {
        var values = ToRouteValues();
        values.Remove("page");

        if (string.IsNullOrWhiteSpace(value))
        {
            values.Remove(key);
        }
        else
        {
            values[key] = value;
        }

        return FromRouteValues(values);
    }

    /// <summary>Adresse relative complète, prête à être partagée.</summary>
    public string ToUrl(string path = "/boutique", IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var values = ToRouteValues();
        if (overrides is not null)
        {
            foreach (var pair in overrides)
            {
                if (string.IsNullOrWhiteSpace(pair.Value))
                {
                    values.Remove(pair.Key);
                }
                else
                {
                    values[pair.Key] = pair.Value;
                }
            }
        }

        if (values.Count == 0)
        {
            return path;
        }

        var query = string.Join("&", values
            .Where(v => !string.IsNullOrWhiteSpace(v.Value))
            .Select(v => $"{Uri.EscapeDataString(v.Key)}={Uri.EscapeDataString(v.Value!)}"));

        return query.Length == 0 ? path : $"{path}?{query}";
    }

    /// <summary>Relit une adresse de catalogue ; les valeurs inconnues retombent sur les défauts.</summary>
    public static CatalogueQuery FromRouteValues(IReadOnlyDictionary<string, string?> values)
    {
        string? Read(string key) =>
            values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        var availability = Read("dispo")?.ToLowerInvariant() switch
        {
            "stock" => "stock",
            "faible" => "faible",
            "rupture" => "rupture",
            _ => "all"
        };

        var sort = Read("tri")?.ToLowerInvariant() switch
        {
            "prix" => "prix",
            "prix-desc" => "prix-desc",
            "note" => "note",
            "populaire" => "populaire",
            "nom" => "nom",
            "nom-desc" => "nom-desc",
            "stock" => "stock",
            _ => "recent"
        };

        var page = int.TryParse(Read("page"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPage)
            ? Math.Max(1, parsedPage)
            : 1;

        return new CatalogueQuery
        {
            Search = Read("q"),
            Family = Read("famille")?.ToLowerInvariant(),
            MinPrice = ParseAmount(Read("prix_min")),
            MaxPrice = ParseAmount(Read("prix_max")),
            MinRating = ParseRating(Read("note")),
            Availability = availability,
            Sort = sort,
            Page = page
        };
    }

    /// <summary>Note minimale lisible : 1 à 5, toute autre valeur est ignorée.</summary>
    private static int? ParseRating(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var rating) && rating is >= 1 and <= 5
            ? rating
            : null;
    }

    /// <summary>Accepte « 120 », « 120,5 » et « 120.50 ».</summary>
    private static float? ParseAmount(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Replace(" ", string.Empty).Replace(',', '.');
        return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) && amount >= 0
            ? amount
            : null;
    }
}

/// <summary>Une famille du catalogue, avec son compteur et son adresse.</summary>
public sealed record CatalogueFamily(
    int CategoryId,
    string Name,
    string Slug,
    string? Image,
    int ProductCount,
    int StockQuantity,
    bool IsSelected)
{
    public string Url => $"/boutique?famille={Uri.EscapeDataString(Slug)}";
}

/// <summary>Puce d'un filtre actif, avec le lien qui le retire.</summary>
public sealed record FilterChip(string Label, string Url);

/// <summary>Proposition d'autocomplétion renvoyée au champ de recherche.</summary>
public sealed record ProductSuggestion(string Name, string CategoryName, string PriceText, string Url);

/// <summary>Catalogue public : la page /boutique et ses filtres.</summary>
public sealed class CatalogueViewModel
{
    private static readonly CultureInfo PriceCulture = CultureInfo.GetCultureInfo("fr-TN");

    public required CatalogueQuery Query { get; init; }

    public required IReadOnlyList<Product> Products { get; init; }

    public required IReadOnlyList<CatalogueFamily> Families { get; init; }

    public required int TotalCount { get; init; }

    public required int TotalPages { get; init; }

    /// <summary>Prix le plus bas du catalogue complet, pour guider les bornes du filtre.</summary>
    public float MinCatalogPrice { get; init; }

    public float MaxCatalogPrice { get; init; }

    public int PageSize => Query.PageSize;

    public int CurrentPage => Query.Page;

    public bool HasActiveFilters => Query.HasActiveFilters;

    public bool HasPrevious => CurrentPage > 1;

    public bool HasNext => CurrentPage < TotalPages;

    public string? FamilyName => Families.FirstOrDefault(f => f.IsSelected)?.Name;

    public string ResultLabel => TotalCount == 1 ? "article trouvé" : "articles trouvés";

    /// <summary>« 1–12 sur 28 ».</summary>
    public string RangeLabel
    {
        get
        {
            if (TotalCount == 0)
            {
                return "aucun article";
            }

            var first = ((CurrentPage - 1) * PageSize) + 1;
            var last = Math.Min(TotalCount, CurrentPage * PageSize);
            return first == last ? $"article {first}" : $"articles {first}–{last}";
        }
    }

    public string PriceHint => $"{MinCatalogPrice.ToString("N0", PriceCulture)} – {MaxCatalogPrice.ToString("N0", PriceCulture)} TND";

    /// <summary>Paramètres à conserver dans les liens de pagination.</summary>
    public Dictionary<string, string?> ToRouteValues() => Query.ToRouteValues();

    public string UrlForPage(int page) => Query.ToUrl("/boutique", new Dictionary<string, string?>
    {
        ["page"] = page > 1 ? page.ToString(CultureInfo.InvariantCulture) : null
    });

    public IReadOnlyList<FilterChip> Chips
    {
        get
        {
            var chips = new List<FilterChip>(4);

            if (!string.IsNullOrWhiteSpace(Query.Search))
            {
                chips.Add(new FilterChip($"« {Query.Search} »", Query.With("q", null).ToUrl()));
            }

            if (FamilyName is not null)
            {
                chips.Add(new FilterChip(FamilyName, Query.With("famille", null).ToUrl()));
            }

            if (Query.MinPrice.HasValue || Query.MaxPrice.HasValue)
            {
                var min = Query.MinPrice?.ToString("N0", PriceCulture) ?? "0";
                var max = Query.MaxPrice?.ToString("N0", PriceCulture) ?? "—";
                var withoutMin = Query.With("prix_min", null);
                chips.Add(new FilterChip(
                    $"Prix {min} – {max} TND",
                    withoutMin.With("prix_max", null).ToUrl()));
            }

            if (Query.MinRating.HasValue)
            {
                chips.Add(new FilterChip($"{Query.MinRating}★ et plus", Query.With("note", null).ToUrl()));
            }

            if (Query.Availability is not null and not "all")
            {
                var label = Query.Availability switch
                {
                    "stock" => "En stock",
                    "faible" => "Stock faible",
                    "rupture" => "Épuisés",
                    _ => Query.Availability
                };
                chips.Add(new FilterChip(label, Query.With("dispo", null).ToUrl()));
            }

            return chips;
        }
    }
}
