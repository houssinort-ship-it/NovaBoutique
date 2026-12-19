using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ProductManagement_DB.Services;

/// <summary>
/// Fabrication des adresses lisibles (« lampe de table alba » → « lampe-de-table-alba »).
/// Les accents sont retirés plutôt que supprimés : « Étagère » devient « etagere ».
/// </summary>
public static partial class SlugHelper
{
    public const int MaxLength = 80;

    public static string ToSlug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Trim().ToLowerInvariant()
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal)
            .Replace("ø", "o", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);

        var decomposed = normalized.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        var flat = builder.ToString().Normalize(NormalizationForm.FormC);
        var slug = Separators().Replace(flat, "-").Trim('-');

        return slug.Length <= MaxLength ? slug : slug[..MaxLength].TrimEnd('-');
    }

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex Separators();
}
