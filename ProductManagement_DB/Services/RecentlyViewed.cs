namespace ProductManagement_DB.Services;

/// <summary>Historique des articles consultés, conservé dans un cookie (aucune donnée serveur).</summary>
public static class RecentlyViewed
{
    public const string CookieName = "nova.recent";
    public const int MaxItems = 12;

    /// <summary>Lit la liste d'identifiants depuis le cookie (séparateur « - »).</summary>
    public static List<int> Read(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new List<int>();
        }

        var ids = new List<int>();
        foreach (var part in raw.Split('-', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part, out var id) && id > 0 && !ids.Contains(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    /// <summary>Sérialise la liste en gardant l'ordre récent → ancien, sans doublon.</summary>
    public static string Write(IEnumerable<int> ids)
    {
        var ordered = new List<int>();
        foreach (var id in ids)
        {
            if (id > 0 && !ordered.Contains(id))
            {
                ordered.Add(id);
            }
        }

        return string.Join("-", ordered.Take(MaxItems));
    }

    /// <summary>Ajoute un article en tête et renvoie la nouvelle valeur du cookie.</summary>
    public static string Push(string? raw, int productId)
    {
        var ids = Read(raw);
        ids.Remove(productId);
        ids.Insert(0, productId);
        return Write(ids);
    }
}
