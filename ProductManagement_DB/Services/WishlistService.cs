using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>Favoris (« Mes favoris ») d'un client.</summary>
public interface IWishlistService
{
    /// <summary>Ajoute l'article s'il est absent, le retire sinon. Renvoie vrai s'il est désormais en favori.</summary>
    Task<bool> ToggleAsync(string userId, int productId, CancellationToken cancellationToken);

    Task<bool> IsInWishlistAsync(string userId, int productId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Product>> GetForUserAsync(string userId, CancellationToken cancellationToken);

    Task<int> CountAsync(string userId, CancellationToken cancellationToken);
}

public sealed class WishlistService : IWishlistService
{
    private readonly AppDbContext context;

    public WishlistService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<bool> ToggleAsync(string userId, int productId, CancellationToken cancellationToken)
    {
        var existing = await context.WishlistItems
            .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId, cancellationToken);

        if (existing is not null)
        {
            context.WishlistItems.Remove(existing);
            await context.SaveChangesAsync(cancellationToken);
            return false;
        }

        var productExists = await context.Products.AnyAsync(p => p.ProductId == productId, cancellationToken);
        if (!productExists)
        {
            return false;
        }

        context.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = productId });
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsInWishlistAsync(string userId, int productId, CancellationToken cancellationToken) =>
        context.WishlistItems.AnyAsync(w => w.UserId == userId && w.ProductId == productId, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetForUserAsync(string userId, CancellationToken cancellationToken)
    {
        return await context.WishlistItems
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .Join(
                context.Products.Include(p => p.Category),
                w => w.ProductId,
                p => p.ProductId,
                (w, p) => p)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(string userId, CancellationToken cancellationToken) =>
        context.WishlistItems.CountAsync(w => w.UserId == userId, cancellationToken);
}
