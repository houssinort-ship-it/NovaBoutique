using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>Résultat de l'application d'un code promo au panier.</summary>
public sealed record PromoApplication(bool IsApplied, string? Code, float Discount, string? Error)
{
    public static readonly PromoApplication None = new(false, null, 0f, null);

    public static PromoApplication Applied(string code, float discount) => new(true, code, discount, null);

    public static PromoApplication Refused(string error) => new(false, null, 0f, error);
}

/// <summary>Validation des codes promotionnels (messages d'erreur en français).</summary>
public interface IPromoService
{
    /// <summary>
    /// Vérifie un code pour un sous-total et un client donnés : existence, activation, dates,
    /// minimum d'achat, limite globale et limite par client. Un code vide renvoie <see cref="PromoApplication.None"/>.
    /// </summary>
    Task<PromoApplication> ValidateAsync(string? code, float subtotal, string? userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<PromoCode>> ListAsync(CancellationToken cancellationToken);

    Task<PromoCode?> GetAsync(int id, CancellationToken cancellationToken);

    Task<PromoCode?> CreateAsync(PromoCode model, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(PromoCode model, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);

    Task<bool> ToggleAsync(int id, CancellationToken cancellationToken);
}

public sealed class PromoService : IPromoService
{
    private readonly AppDbContext context;

    public PromoService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<PromoApplication> ValidateAsync(string? code, float subtotal, string? userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return PromoApplication.None;
        }

        var normalized = code.Trim();
        var lookup = normalized.ToLowerInvariant();

        var promo = await context.PromoCodes
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code.ToLower() == lookup, cancellationToken);

        if (promo is null)
        {
            return PromoApplication.Refused("Ce code promo n'existe pas. Vérifiez la saisie.");
        }

        if (!promo.IsActive)
        {
            return PromoApplication.Refused("Ce code promo n'est plus actif.");
        }

        var now = DateTime.UtcNow;
        if (promo.StartsAt.HasValue && now < promo.StartsAt.Value)
        {
            return PromoApplication.Refused("Ce code promo n'est pas encore valable.");
        }

        if (promo.EndsAt.HasValue && now > promo.EndsAt.Value)
        {
            return PromoApplication.Refused("Ce code promo a expiré.");
        }

        if (subtotal < promo.MinOrderAmount)
        {
            return PromoApplication.Refused(
                $"Ce code s'applique à partir de {promo.MinOrderAmount:0.###} TND d'achat.");
        }

        // Limite d'utilisation globale (commandes non annulées utilisant ce code).
        if (promo.UsageLimit.HasValue)
        {
            var used = await context.Orders.CountAsync(
                o => o.PromoCode != null && o.PromoCode.ToLower() == lookup && o.Status != OrderStatus.Cancelled,
                cancellationToken);

            if (used >= promo.UsageLimit.Value)
            {
                return PromoApplication.Refused("Ce code promo a atteint sa limite d'utilisation.");
            }
        }

        // Limite par client.
        if (promo.PerUserLimit.HasValue && !string.IsNullOrEmpty(userId))
        {
            var usedByUser = await context.Orders.CountAsync(
                o => o.UserId == userId && o.PromoCode != null && o.PromoCode.ToLower() == lookup && o.Status != OrderStatus.Cancelled,
                cancellationToken);

            if (usedByUser >= promo.PerUserLimit.Value)
            {
                return PromoApplication.Refused("Vous avez déjà utilisé ce code le nombre de fois autorisé.");
            }
        }

        var discount = promo.Type == PromoType.Percentage
            ? subtotal * (promo.Value / 100f)
            : promo.Value;

        discount = MathF.Round(Math.Clamp(discount, 0f, subtotal), 2);

        return PromoApplication.Applied(promo.Code, discount);
    }

    public async Task<IReadOnlyList<PromoCode>> ListAsync(CancellationToken cancellationToken) =>
        await context.PromoCodes
            .AsNoTracking()
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Code)
            .ToListAsync(cancellationToken);

    public Task<PromoCode?> GetAsync(int id, CancellationToken cancellationToken) =>
        context.PromoCodes.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<PromoCode?> CreateAsync(PromoCode model, CancellationToken cancellationToken)
    {
        var code = model.Code.Trim().ToUpperInvariant();
        if (await context.PromoCodes.AnyAsync(p => p.Code == code, cancellationToken))
        {
            return null;
        }

        model.Code = code;
        context.PromoCodes.Add(model);
        await context.SaveChangesAsync(cancellationToken);
        return model;
    }

    public async Task<bool> UpdateAsync(PromoCode model, CancellationToken cancellationToken)
    {
        var entity = await context.PromoCodes.FirstOrDefaultAsync(p => p.Id == model.Id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        var code = model.Code.Trim().ToUpperInvariant();
        if (await context.PromoCodes.AnyAsync(p => p.Code == code && p.Id != model.Id, cancellationToken))
        {
            return false;
        }

        entity.Code = code;
        entity.Type = model.Type;
        entity.Value = model.Value;
        entity.MinOrderAmount = model.MinOrderAmount;
        entity.StartsAt = model.StartsAt;
        entity.EndsAt = model.EndsAt;
        entity.UsageLimit = model.UsageLimit;
        entity.PerUserLimit = model.PerUserLimit;
        entity.IsActive = model.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.PromoCodes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        context.PromoCodes.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ToggleAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.PromoCodes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.IsActive = !entity.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
