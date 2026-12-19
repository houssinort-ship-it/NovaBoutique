using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

/// <summary>Lecture du catalogue côté vitrine : fiche article et suggestions.</summary>
public interface IShopService
{
    /// <summary>Fiche article par son adresse lisible, ou <c>null</c> si elle n'existe pas.</summary>
    Task<ProductDetailViewModel?> GetDetailAsync(string slug, string canonicalUrl, CancellationToken cancellationToken = default);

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
