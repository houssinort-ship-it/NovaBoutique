using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

/// <summary>Lecture du catalogue côté vitrine : fiche article et suggestions.</summary>
public interface IShopService
{
    /// <summary>Fiche article par son adresse lisible, ou <c>null</c> si elle n'existe pas.</summary>
    Task<ProductDetailViewModel?> GetDetailAsync(string slug, string canonicalUrl, CancellationToken cancellationToken = default);

    /// <summary>Catalogue public filtré, trié et paginé (page /boutique).</summary>
    Task<CatalogueViewModel> GetCatalogueAsync(CatalogueQuery query, CancellationToken cancellationToken = default);

    /// <summary>Quelques noms d'articles pour l'autocomplétion du champ de recherche.</summary>
    Task<IReadOnlyList<ProductSuggestion>> SuggestAsync(string? term, int take = 6, CancellationToken cancellationToken = default);

    /// <summary>Articles de la même famille, hors article courant, les plus récents d'abord.</summary>
    Task<IReadOnlyList<Product>> GetRelatedAsync(int categoryId, int excludedProductId, int take = 4, CancellationToken cancellationToken = default);
}

public sealed class ShopService : IShopService
{
    private readonly AppDbContext context;

    public ShopService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<ProductDetailViewModel?> GetDetailAsync(
        string slug,
        string canonicalUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return null;
        }

        var normalized = slug.Trim().ToLowerInvariant();

        var product = await context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Slug == normalized, cancellationToken);

        if (product is null)
        {
            return null;
        }

        var related = await GetRelatedAsync(product.CategoryId, product.ProductId, 4, cancellationToken);

        return new ProductDetailViewModel
        {
            Product = product,
            Gallery = BuildGallery(product),
            Related = related,
            CanonicalUrl = canonicalUrl,
            ShareUrl = canonicalUrl
        };
    }

    public async Task<IReadOnlyList<Product>> GetRelatedAsync(
        int categoryId,
        int excludedProductId,
        int take = 4,
        CancellationToken cancellationToken = default)
    {
        return await context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.CategoryId == categoryId && p.ProductId != excludedProductId)
            .OrderByDescending(p => p.QteStock > 0)
            .ThenByDescending(p => p.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<CatalogueViewModel> GetCatalogueAsync(
        CatalogueQuery query,
        CancellationToken cancellationToken = default)
    {
        var pageSize = query.PageSize <= 0 ? CatalogueQuery.DefaultPageSize : query.PageSize;

        // Familles : une vignette par rayon, avec son compteur réel.
        var categories = await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .ToListAsync(cancellationToken);

        var aggregates = await context.Products
            .AsNoTracking()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count(), Stock = g.Sum(p => p.QteStock) })
            .ToListAsync(cancellationToken);

        var counts = aggregates.ToDictionary(a => a.CategoryId, a => (a.Count, a.Stock));

        var families = categories
            .Select(c =>
            {
                var slug = SlugHelper.ToSlug(c.CategoryName);
                var stats = counts.TryGetValue(c.CategoryId, out var found) ? found : (Count: 0, Stock: 0);
                return new CatalogueFamily(
                    c.CategoryId,
                    c.CategoryName,
                    slug,
                    c.Image,
                    stats.Count,
                    stats.Stock,
                    string.Equals(slug, query.Family, StringComparison.OrdinalIgnoreCase));
            })
            .ToList();

        var bounds = await context.Products
            .AsNoTracking()
            .Select(p => p.Price)
            .ToListAsync(cancellationToken);

        var products = context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();

        // Comparaison en minuscules des deux côtés : le résultat ne dépend pas
        // de la collation de la base (SQL Server est insensible à la casse, pas le stockage en mémoire).
        var term = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            products = products.Where(p =>
                p.Name.ToLower().Contains(term)
                || (p.Category != null && p.Category.CategoryName.ToLower().Contains(term))
                || (p.Material != null && p.Material.ToLower().Contains(term)));
        }

        var selectedFamily = families.FirstOrDefault(f => f.IsSelected);
        if (selectedFamily is not null)
        {
            products = products.Where(p => p.CategoryId == selectedFamily.CategoryId);
        }

        if (query.MinPrice.HasValue)
        {
            products = products.Where(p => p.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            products = products.Where(p => p.Price <= query.MaxPrice.Value);
        }

        products = query.Availability switch
        {
            "stock" => products.Where(p => p.QteStock > 0),
            "faible" => products.Where(p => p.QteStock > 0 && p.QteStock <= p.StockAlertThreshold),
            "rupture" => products.Where(p => p.QteStock <= 0),
            _ => products
        };

        // Note minimale : seuls les articles déjà notés peuvent satisfaire un seuil.
        if (query.MinRating is >= 1 and <= 5)
        {
            var ratingFloor = query.MinRating.Value;
            products = products.Where(p => p.RatingCount > 0 && p.RatingAverage >= ratingFloor);
        }

        products = query.Sort switch
        {
            "prix" => products.OrderBy(p => p.Price).ThenBy(p => p.Name),
            "prix-desc" => products.OrderByDescending(p => p.Price).ThenBy(p => p.Name),
            "note" => products.OrderByDescending(p => p.RatingAverage).ThenByDescending(p => p.RatingCount).ThenByDescending(p => p.CreatedAt),
            // Populaires : les articles les plus commandés d'abord (quantités cumulées).
            "populaire" => products
                .OrderByDescending(p => context.OrderItems.Where(oi => oi.ProductId == p.ProductId).Sum(oi => (int?)oi.Quantity) ?? 0)
                .ThenByDescending(p => p.CreatedAt),
            "nom" => products.OrderBy(p => p.Name),
            "nom-desc" => products.OrderByDescending(p => p.Name),
            "stock" => products.OrderByDescending(p => p.QteStock).ThenBy(p => p.Name),
            _ => products.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.ProductId)
        };

        var total = await products.CountAsync(cancellationToken);
        var totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        var page = Math.Clamp(query.Page, 1, totalPages);

        var items = await products
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var effective = page == query.Page ? query : CatalogueQuery.FromRouteValues(
            new Dictionary<string, string?>(query.ToRouteValues()) { ["page"] = page > 1 ? page.ToString(System.Globalization.CultureInfo.InvariantCulture) : null });

        return new CatalogueViewModel
        {
            Query = new CatalogueQuery
            {
                Search = effective.Search,
                Family = effective.Family,
                MinPrice = effective.MinPrice,
                MaxPrice = effective.MaxPrice,
                MinRating = effective.MinRating,
                Availability = effective.Availability,
                Sort = effective.Sort,
                Page = page,
                PageSize = pageSize
            },
            Products = items,
            Families = families,
            TotalCount = total,
            TotalPages = totalPages,
            MinCatalogPrice = bounds.Count == 0 ? 0 : bounds.Min(),
            MaxCatalogPrice = bounds.Count == 0 ? 0 : bounds.Max()
        };
    }

    public async Task<IReadOnlyList<ProductSuggestion>> SuggestAsync(
        string? term,
        int take = 6,
        CancellationToken cancellationToken = default)
    {
        var cleaned = term?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(cleaned) || cleaned.Length < 2)
        {
            return Array.Empty<ProductSuggestion>();
        }

        take = Math.Clamp(take, 1, 10);
        var culture = System.Globalization.CultureInfo.GetCultureInfo("fr-TN");

        var matches = await context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.Name.ToLower().Contains(cleaned) || (p.Category != null && p.Category.CategoryName.ToLower().Contains(cleaned)))
            .OrderByDescending(p => p.QteStock > 0)
            .ThenBy(p => p.Name)
            .Take(take)
            .ToListAsync(cancellationToken);

        return matches
            .Select(p => new ProductSuggestion(
                p.Name,
                p.Category?.CategoryName ?? "Sans catégorie",
                p.EffectivePrice.ToString("N3", culture) + " TND",
                string.IsNullOrWhiteSpace(p.Slug) ? $"/Product/Details/{p.ProductId}" : "/boutique/" + p.Slug))
            .ToList();
    }

    /// <summary>
    /// Photo principale d'abord, puis les vues supplémentaires triées ; un fichier
    /// déjà présent n'est jamais proposé deux fois.
    /// </summary>
    private static IReadOnlyList<ProductGalleryItem> BuildGallery(Product product)
    {
        var gallery = new List<ProductGalleryItem>(4);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(string? fileName, string alt)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !seen.Add(fileName))
            {
                return;
            }

            gallery.Add(new ProductGalleryItem(fileName, alt));
        }

        Add(product.Image, product.Name);

        foreach (var image in product.Images.OrderBy(i => i.Position).ThenBy(i => i.ProductImageId))
        {
            Add(image.FileName, string.IsNullOrWhiteSpace(image.AltText) ? product.Name : image.AltText);
        }

        if (gallery.Count == 0)
        {
            gallery.Add(new ProductGalleryItem(Product.DefaultImage, product.Name));
        }

        return gallery;
    }
}
