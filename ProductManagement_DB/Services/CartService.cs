using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Help;

namespace ProductManagement_DB.Services;

/// <summary>
/// Tarification du panier : frais de port et seuil de livraison offerte.
/// Centralisé ici pour que la page panier, le mini-panier et les réponses AJAX
/// annoncent toujours le même montant.
/// </summary>
public static class CartPricing
{
    public const float FreeShippingThreshold = 300f;
    public const float ShippingFee = 8f;

    public static float ShippingFor(float subtotal)
    {
        if (subtotal <= 0)
        {
            return 0f;
        }

        return subtotal >= FreeShippingThreshold ? 0f : ShippingFee;
    }
}

/// <summary>
/// Persistance du panier des utilisateurs connectés.
/// Le panier « vivant » reste celui de la session (<see cref="ListeCart"/>) afin de ne rien
/// casser ; cette couche recopie/recharge l'état en base pour le conserver d'une session à l'autre
/// et fusionne le panier invité lors de la connexion.
/// </summary>
public interface ICartService
{
    /// <summary>Recopie le panier de la session vers la base pour l'utilisateur.</summary>
    Task SyncAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Recharge le panier depuis la base si celui de la session est vide.</summary>
    Task HydrateAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Fusionne le panier invité (session) dans le panier enregistré, puis recharge le tout.</summary>
    Task MergeGuestIntoUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Supprime le panier enregistré de l'utilisateur.</summary>
    Task ClearUserCartAsync(string userId, CancellationToken cancellationToken = default);
}

public sealed class CartService : ICartService
{
    private readonly AppDbContext context;

    public CartService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task SyncAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        var sessionLines = ListeCart.Instance.Items
            .Select(i => (i.ProductId, i.quantite))
            .ToDictionary(x => x.ProductId, x => x.quantite);

        var stored = await context.CartItems
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);

        var byProduct = stored.ToDictionary(c => c.ProductId);

        foreach (var (productId, quantity) in sessionLines)
        {
            if (byProduct.TryGetValue(productId, out var row))
            {
                row.Quantity = quantity;
                byProduct.Remove(productId);
            }
            else
            {
                context.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = quantity });
            }
        }

        // Les lignes retirées du panier de session disparaissent aussi de la base.
        context.CartItems.RemoveRange(byProduct.Values);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task HydrateAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId) || ListeCart.Instance.Items.Count > 0)
        {
            return;
        }

        var rows = await context.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .Select(c => new { c.ProductId, c.Quantity })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return;
        }

        var products = await context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => rows.Select(r => r.ProductId).Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, cancellationToken);

        foreach (var row in rows)
        {
            if (!products.TryGetValue(row.ProductId, out var product) || product.QteStock <= 0)
            {
                continue;
            }

            ListeCart.Instance.SetItemQuantity(product, Math.Min(row.Quantity, product.QteStock));
        }
    }

    public async Task MergeGuestIntoUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        var guestLines = ListeCart.Instance.Items
            .GroupBy(i => i.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.quantite));

        var storedRows = await context.CartItems
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);
        var byProduct = storedRows.ToDictionary(c => c.ProductId);

        if (guestLines.Count > 0)
        {
            // On n'ajoute que des articles encore présents dans le catalogue.
            var validIds = await context.Products
                .Where(p => guestLines.Keys.Contains(p.ProductId))
                .Select(p => p.ProductId)
                .ToListAsync(cancellationToken);

            foreach (var productId in validIds)
            {
                var quantity = guestLines[productId];
                if (byProduct.TryGetValue(productId, out var row))
                {
                    row.Quantity += quantity;
                }
                else
                {
                    var fresh = new CartItem { UserId = userId, ProductId = productId, Quantity = quantity };
                    context.CartItems.Add(fresh);
                    byProduct[productId] = fresh;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        // La session reprend l'état fusionné de la base.
        var merged = await context.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new { c.ProductId, c.Quantity })
            .ToListAsync(cancellationToken);

        var products = await context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => merged.Select(m => m.ProductId).Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, cancellationToken);

        ListeCart.Instance.Clear();
        foreach (var line in merged)
        {
            if (products.TryGetValue(line.ProductId, out var product) && product.QteStock > 0)
            {
                ListeCart.Instance.SetItemQuantity(product, Math.Min(line.Quantity, product.QteStock));
            }
        }
    }

    public async Task ClearUserCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        var rows = await context.CartItems.Where(c => c.UserId == userId).ToListAsync(cancellationToken);
        if (rows.Count > 0)
        {
            context.CartItems.RemoveRange(rows);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
