using System.Text;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>
/// Implémentation de développement : l'e-mail de confirmation est écrit dans le journal.
/// Aucun serveur SMTP n'est contacté, le flux de commande reste entièrement testable.
/// </summary>
public sealed class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> logger;

    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
    {
        this.logger = logger;
    }

    public Task SendOrderConfirmationAsync(Order order, CancellationToken cancellationToken)
    {
        var body = new StringBuilder();
        body.AppendLine("===== E-MAIL DE CONFIRMATION (démo — aucun envoi réel) =====");
        body.AppendLine($"À         : {order.Email}");
        body.AppendLine($"Objet     : Votre commande {order.OrderNumber} est confirmée");
        body.AppendLine($"Commande  : {order.OrderNumber} — {order.Status.Label()}");
        body.AppendLine($"Client    : {order.CustomerName} ({order.Phone})");
        body.AppendLine($"Livraison : {order.Address}, {order.City}, {order.Governorate}");
        body.AppendLine("Articles  :");
        foreach (var item in order.Items)
        {
            body.AppendLine($"  - {item.Quantity} × {item.ProductName} @ {item.Price:N3} TND = {item.LineTotal:N3} TND");
        }

        body.AppendLine($"Sous-total: {order.Subtotal:N3} TND");
        body.AppendLine($"Livraison : {order.ShippingFee:N3} TND");
        if (order.DiscountAmount > 0)
        {
            body.AppendLine($"Remise    : -{order.DiscountAmount:N3} TND" + (order.PromoCode is null ? string.Empty : $" (code {order.PromoCode})"));
        }

        body.AppendLine($"TOTAL     : {order.TotalAmount:N3} TND");
        body.AppendLine("==========================================================");

        logger.LogInformation("{EmailBody}", body.ToString());
        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(string email, string resetLink, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "===== E-MAIL DE RÉINITIALISATION (démo — aucun envoi réel) =====\nÀ    : {Email}\nLien : {Link}\n==============================================================",
            email, resetLink);
        return Task.CompletedTask;
    }

    public Task SendNewsletterConfirmationAsync(string email, string confirmLink, string unsubscribeLink, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "===== E-MAIL NEWSLETTER — DOUBLE OPT-IN (démo) =====\nÀ           : {Email}\nConfirmer   : {Confirm}\nSe désinscrire : {Unsubscribe}\n====================================================",
            email, confirmLink, unsubscribeLink);
        return Task.CompletedTask;
    }

    public Task SendContactMessageAsync(string name, string email, string subject, string message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "===== MESSAGE DE CONTACT (démo — aucun envoi réel) =====\nDe      : {Name} <{Email}>\nSujet   : {Subject}\nMessage : {Message}\n========================================================",
            name, email, subject, message);
        return Task.CompletedTask;
    }
}
