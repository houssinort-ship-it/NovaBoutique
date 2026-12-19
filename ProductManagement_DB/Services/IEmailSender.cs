using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>
/// Envoi des e-mails transactionnels.
/// En développement, <see cref="ConsoleEmailSender"/> se contente de journaliser le message ;
/// en production, une implémentation SMTP prendra le relais sans changer les appelants.
/// </summary>
public interface IEmailSender
{
    Task SendOrderConfirmationAsync(Order order, CancellationToken cancellationToken);

    Task SendPasswordResetAsync(string email, string resetLink, CancellationToken cancellationToken);

    Task SendNewsletterConfirmationAsync(string email, string confirmLink, string unsubscribeLink, CancellationToken cancellationToken);

    Task SendContactMessageAsync(string name, string email, string subject, string message, CancellationToken cancellationToken);
}
