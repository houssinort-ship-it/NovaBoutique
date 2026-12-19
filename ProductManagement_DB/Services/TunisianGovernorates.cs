namespace ProductManagement_DB.Services;

/// <summary>Les 24 gouvernorats de Tunisie (libellés français), pour le menu déroulant de commande.</summary>
public static class TunisianGovernorates
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "Ariana",
        "Béja",
        "Ben Arous",
        "Bizerte",
        "Gabès",
        "Gafsa",
        "Jendouba",
        "Kairouan",
        "Kasserine",
        "Kébili",
        "Le Kef",
        "Mahdia",
        "La Manouba",
        "Médenine",
        "Monastir",
        "Nabeul",
        "Sfax",
        "Sidi Bouzid",
        "Siliana",
        "Sousse",
        "Tataouine",
        "Tozeur",
        "Tunis",
        "Zaghouan"
    };

    public static bool IsValid(string? governorate) =>
        !string.IsNullOrWhiteSpace(governorate)
        && All.Contains(governorate.Trim(), StringComparer.OrdinalIgnoreCase);
}
