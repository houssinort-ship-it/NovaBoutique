using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

public sealed record NewsletterResult(bool Success, string Message)
{
    public static NewsletterResult Ok(string message) => new(true, message);
    public static NewsletterResult Fail(string message) => new(false, message);
}

/// <summary>
/// Lettre d'information avec double opt-in simulé : l'inscription crée une demande « en attente »,
/// un e-mail (journalisé en développement) contient le lien de confirmation, et la désinscription
/// utilise le même jeton.
/// </summary>
public interface INewsletterService
{
    Task<NewsletterResult> SubscribeAsync(string email, string baseUrl, CancellationToken cancellationToken);

    Task<bool> ConfirmAsync(string token, CancellationToken cancellationToken);

    Task<bool> UnsubscribeAsync(string token, CancellationToken cancellationToken);
}

public sealed class NewsletterService : INewsletterService
{
    private readonly AppDbContext context;
    private readonly IEmailSender emailSender;

    public NewsletterService(AppDbContext context, IEmailSender emailSender)
    {
        this.context = context;
        this.emailSender = emailSender;
    }

    public async Task<NewsletterResult> SubscribeAsync(string email, string baseUrl, CancellationToken cancellationToken)
    {
        var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized.Length < 5 || !normalized.Contains('@') || normalized.EndsWith('@'))
        {
            return NewsletterResult.Fail("Indiquez une adresse e-mail valide.");
        }

        var existing = await context.NewsletterSubscribers.FirstOrDefaultAsync(n => n.Email == normalized, cancellationToken);

        if (existing is not null && existing.IsConfirmed)
        {
            return NewsletterResult.Fail("Cette adresse est déjà abonnée à la lettre NØVA.");
        }

        var token = Guid.NewGuid().ToString("N");

        if (existing is not null)
        {
            existing.Token = token;
            existing.UnsubscribedAt = null;
        }
        else
        {
            context.NewsletterSubscribers.Add(new NewsletterSubscriber
            {
                Email = normalized,
                Token = token,
                IsConfirmed = false
            });
        }

        await context.SaveChangesAsync(cancellationToken);

        var confirmLink = $"{baseUrl.TrimEnd('/')}/Newsletter/Confirm?token={token}";
        var unsubscribeLink = $"{baseUrl.TrimEnd('/')}/Newsletter/Unsubscribe?token={token}";
        await emailSender.SendNewsletterConfirmationAsync(normalized, confirmLink, unsubscribeLink, cancellationToken);

        return NewsletterResult.Ok("Merci ! Un e-mail de confirmation vient de vous être envoyé.");
    }

    public async Task<bool> ConfirmAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var subscriber = await context.NewsletterSubscribers.FirstOrDefaultAsync(n => n.Token == token, cancellationToken);
        if (subscriber is null)
        {
            return false;
        }

        subscriber.IsConfirmed = true;
        subscriber.ConfirmedAt = DateTime.UtcNow;
        subscriber.UnsubscribedAt = null;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UnsubscribeAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var subscriber = await context.NewsletterSubscribers.FirstOrDefaultAsync(n => n.Token == token, cancellationToken);
        if (subscriber is null)
        {
            return false;
        }

        subscriber.IsConfirmed = false;
        subscriber.UnsubscribedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
