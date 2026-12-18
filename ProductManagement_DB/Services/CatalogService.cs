using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Repositories;

namespace ProductManagement_DB.Services;

public enum CatalogStatus
{
    Success,
    NotFound,
    Invalid,
    Conflict
}

public sealed record CatalogResult(CatalogStatus Status, string? Message = null, int? Id = null)
{
    public bool Succeeded => Status == CatalogStatus.Success;

    public static CatalogResult Ok(int? id = null, string? message = null) => new(CatalogStatus.Success, message, id);

    public static CatalogResult NotFound(string message) => new(CatalogStatus.NotFound, message);

    public static CatalogResult Conflict(string message) => new(CatalogStatus.Conflict, message);

    public static CatalogResult Invalid(string message) => new(CatalogStatus.Invalid, message);
}

/// <summary>
/// Règles métier du catalogue (articles + catégories).
/// Les contrôleurs restent fins : ils délèguent ici la validation métier et la persistance.
/// </summary>
public interface ICatalogService
{
    Task<CatalogResult> CreateProductAsync(Product product, CancellationToken cancellationToken = default);

    Task<CatalogResult> UpdateProductAsync(Product product, CancellationToken cancellationToken = default);

    Task<CatalogResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default);

    Task<CatalogResult> CreateCategoryAsync(string name, CancellationToken cancellationToken = default);

    Task<CatalogResult> UpdateCategoryAsync(int id, string name, CancellationToken cancellationToken = default);

    Task<CatalogResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class CatalogService : ICatalogService
{
    private readonly IProductRepository products;
    private readonly ICategorieRepository categories;
    private readonly ILogger<CatalogService> logger;

    public CatalogService(IProductRepository products, ICategorieRepository categories, ILogger<CatalogService> logger)
    {
        this.products = products;
        this.categories = categories;
        this.logger = logger;
    }

    public async Task<CatalogResult> CreateProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!await categories.ExistsAsync(product.CategoryId, cancellationToken))
        {
            return CatalogResult.Invalid("La catégorie sélectionnée n'existe pas.");
        }

        product.Name = product.Name.Trim();
        product.IsDeleted = false;
        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = null;

        await products.AddAsync(product, cancellationToken);
        logger.LogInformation("Article {ProductId} ({Name}) créé.", product.ProductId, product.Name);
        return CatalogResult.Ok(product.ProductId);
    }

    public async Task<CatalogResult> UpdateProductAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!await products.ExistsAsync(product.ProductId, cancellationToken))
        {
            return CatalogResult.NotFound("Cet article n'existe plus.");
        }

        if (!await categories.ExistsAsync(product.CategoryId, cancellationToken))
        {
            return CatalogResult.Invalid("La catégorie sélectionnée n'existe pas.");
        }

        product.Name = product.Name.Trim();
        var updated = await products.UpdateAsync(product, cancellationToken);
        if (updated is null)
        {
            return CatalogResult.NotFound("Cet article n'existe plus.");
        }

        logger.LogInformation("Article {ProductId} mis à jour.", product.ProductId);
        return CatalogResult.Ok(product.ProductId);
    }

    public async Task<CatalogResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await products.SoftDeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return CatalogResult.NotFound("Cet article n'existe plus.");
        }

        logger.LogInformation("Article {ProductId} supprimé (suppression douce).", id);
        return CatalogResult.Ok(id);
    }

    public async Task<CatalogResult> CreateCategoryAsync(string name, CancellationToken cancellationToken = default)
    {
        var normalized = (name ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return CatalogResult.Invalid("Le nom de la catégorie est obligatoire.");
        }

        if (await categories.NameExistsAsync(normalized, null, cancellationToken))
        {
            return CatalogResult.Conflict("Une catégorie porte déjà ce nom.");
        }

        var category = new Category { CategoryName = normalized };
        await categories.AddAsync(category, cancellationToken);
        logger.LogInformation("Catégorie {CategoryId} ({Name}) créée.", category.CategoryId, category.CategoryName);
        return CatalogResult.Ok(category.CategoryId);
    }

    public async Task<CatalogResult> UpdateCategoryAsync(int id, string name, CancellationToken cancellationToken = default)
    {
        var normalized = (name ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            return CatalogResult.Invalid("Le nom de la catégorie est obligatoire.");
        }

        if (!await categories.ExistsAsync(id, cancellationToken))
        {
            return CatalogResult.NotFound("Cette catégorie n'existe plus.");
        }

        if (await categories.NameExistsAsync(normalized, id, cancellationToken))
        {
            return CatalogResult.Conflict("Une catégorie porte déjà ce nom.");
        }

        var updated = await categories.UpdateAsync(new Category { CategoryId = id, CategoryName = normalized }, cancellationToken);
        if (updated is null)
        {
            return CatalogResult.NotFound("Cette catégorie n'existe plus.");
        }

        logger.LogInformation("Catégorie {CategoryId} mise à jour.", id);
        return CatalogResult.Ok(id);
    }

    public async Task<CatalogResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!await categories.ExistsAsync(id, cancellationToken))
        {
            return CatalogResult.NotFound("Cette catégorie n'existe plus.");
        }

        var count = await categories.CountProductsAsync(id, cancellationToken);
        if (count > 0)
        {
            return CatalogResult.Conflict(
                $"Impossible de supprimer cette catégorie : {count} article(s) y sont encore rattachés.");
        }

        var deleted = await categories.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return CatalogResult.NotFound("Cette catégorie n'existe plus.");
        }

        logger.LogInformation("Catégorie {CategoryId} supprimée.", id);
        return CatalogResult.Ok(id);
    }
}
