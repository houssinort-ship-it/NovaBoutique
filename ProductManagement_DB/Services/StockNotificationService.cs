using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>Demandes « Me prévenir du retour » des articles épuisés.</summary>
public interface IStockNotificationService
{
    /// <summary>Enregistre une demande (dédupliquée par article + e-mail). Renvoie vrai si une nouvelle demande est créée.</summary>
    Task<bool> SubscribeAsync(int productId, string email, string? userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<StockNotification>> ListAsync(CancellationToken cancellationToken);
}

public sealed class StockNotificationService : IStockNotificationService
{
    private readonly AppDbContext context;

    public StockNotificationService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<bool> SubscribeAsync(int productId, string email, string? userId, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length == 0 || !normalized.Contains('@'))
        {
            return false;
        }

        var productExists = await context.Products.AnyAsync(p => p.ProductId == productId, cancellationToken);
        if (!productExists)
        {
            return false;
        }

        var already = await context.StockNotifications
            .AnyAsync(s => s.ProductId == productId && s.Email.ToLower() == normalized, cancellationToken);
        if (already)
        {
            return false;
        }

        context.StockNotifications.Add(new StockNotification
        {
            ProductId = productId,
            Email = normalized,
            UserId = userId
        });

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<StockNotification>> ListAsync(CancellationToken cancellationToken) =>
        await context.StockNotifications
            .AsNoTracking()
            .Include(s => s.Product)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
}
