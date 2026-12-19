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
    /// Vérifie un code pour un sous-total donné. Un code vide renvoie <see cref="PromoApplication.None"/> ;
    /// un code invalide renvoie un message d'erreur, un code valide la remise calculée.
    /// </summary>
    Task<PromoApplication> ValidateAsync(string? code, float subtotal, CancellationToken cancellationToken = default(CancellationToken));
}

public sealed class PromoService : IPromoService
{
    private readonly AppDbContext context;

    public PromoService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<PromoApplication> ValidateAsync(string? code, float subtotal, CancellationToken cancellationToken = default(CancellationToken))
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

        var discount = promo.Type == PromoType.Percentage
            ? subtotal * (promo.Value / 100f)
            : promo.Value;

        discount = MathF.Round(Math.Clamp(discount, 0f, subtotal), 2);

        return PromoApplication.Applied(promo.Code, discount);
    }
}
