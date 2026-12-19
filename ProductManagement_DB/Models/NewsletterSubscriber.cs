namespace ProductManagement_DB.Models;

/// <summary>
/// Abonné à la lettre d'information (double opt-in simulé).
/// La confirmation passe par un jeton unique envoyé par e-mail.
/// </summary>
public class NewsletterSubscriber
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    /// <summary>Jeton unique utilisé pour le lien de confirmation / désinscription.</summary>
    public string Token { get; set; } = string.Empty;

    public bool IsConfirmed { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ConfirmedAt { get; set; }

    public DateTime? UnsubscribedAt { get; set; }
}
