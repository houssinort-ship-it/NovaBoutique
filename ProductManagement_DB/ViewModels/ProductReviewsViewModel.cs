using System.Globalization;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>Un avis affiché sur la fiche article, avec le prénom du client.</summary>
public sealed record ReviewView(string Author, int Rating, string? Comment, DateTime CreatedAt);

/// <summary>Avis approuvés d'un article, moyenne et répartition des notes.</summary>
public sealed class ProductReviewsViewModel
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-TN");

    public IReadOnlyList<ReviewView> Reviews { get; init; } = Array.Empty<ReviewView>();

    public double Average { get; init; }

    public int Count { get; init; }

    /// <summary>Nombre d'avis par note, index 1 à 5.</summary>
    public IReadOnlyDictionary<int, int> Distribution { get; init; } = new Dictionary<int, int>();

    public bool HasReviews => Count > 0;

    public string AverageText => Average.ToString("0.0", Culture);

    public int Rounded => (int)Math.Round(Average, MidpointRounding.AwayFromZero);

    public int PercentFor(int star) =>
        Count == 0 ? 0 : (int)Math.Round(Distribution.GetValueOrDefault(star) * 100.0 / Count);

    public static readonly ProductReviewsViewModel Empty = new();
}
