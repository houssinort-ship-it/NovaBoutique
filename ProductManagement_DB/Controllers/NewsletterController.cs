using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Controllers;

/// <summary>Lettre d'information : inscription (double opt-in), confirmation et désinscription.</summary>
public class NewsletterController : Controller
{
    private readonly INewsletterService newsletterService;

    public NewsletterController(INewsletterService newsletterService)
    {
        this.newsletterService = newsletterService;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Subscribe(string email, string? returnUrl, CancellationToken cancellationToken)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var result = await newsletterService.SubscribeAsync(email, baseUrl, cancellationToken);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        return RedirectBack(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Confirm(string token, CancellationToken cancellationToken)
    {
        var confirmed = await newsletterService.ConfirmAsync(token, cancellationToken);
        return Result(
            confirmed,
            "Inscription confirmée",
            confirmed
                ? "Votre inscription à la lettre NØVA est confirmée. Merci !"
                : "Ce lien de confirmation n'est pas valide ou a déjà été utilisé.");
    }

    [HttpGet]
    public async Task<IActionResult> Unsubscribe(string token, CancellationToken cancellationToken)
    {
        var done = await newsletterService.UnsubscribeAsync(token, cancellationToken);
        return Result(
            done,
            "Désinscription",
            done
                ? "Vous êtes désinscrit de la lettre NØVA. Vous pouvez vous réinscrire à tout moment."
                : "Ce lien de désinscription n'est pas valide.");
    }

    private IActionResult Result(bool success, string title, string message)
    {
        ViewData["Title"] = title;
        ViewData["Ok"] = success;
        ViewData["Message"] = message;
        return View("Result");
    }

    private IActionResult RedirectBack(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
