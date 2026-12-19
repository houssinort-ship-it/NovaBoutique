using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>Pages éditoriales et formulaire de contact.</summary>
public class PagesController : Controller
{
    private readonly AppDbContext context;
    private readonly IEmailSender emailSender;
    private readonly ILogger<PagesController> logger;

    public PagesController(AppDbContext context, IEmailSender emailSender, ILogger<PagesController> logger)
    {
        this.context = context;
        this.emailSender = emailSender;
        this.logger = logger;
    }

    [HttpGet("/a-propos")]
    [OutputCache(Duration = 300)]
    public IActionResult APropos() => View();

    [HttpGet("/livraison-retours")]
    [OutputCache(Duration = 300)]
    public IActionResult Livraison() => View();

    [HttpGet("/faq")]
    [OutputCache(Duration = 300)]
    public IActionResult Faq() => View();

    [HttpGet("/cgv")]
    [OutputCache(Duration = 300)]
    public IActionResult Cgv() => View();

    [HttpGet("/mentions-legales")]
    [OutputCache(Duration = 300)]
    public IActionResult Mentions() => View();

    [HttpGet("/contact")]
    public IActionResult Contact() => View(new ContactFormViewModel());

    [HttpPost("/contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        context.ContactMessages.Add(new ContactMessage
        {
            Name = model.Name.Trim(),
            Email = model.Email.Trim(),
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        });
        await context.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendContactMessageAsync(model.Name, model.Email, model.Subject, model.Message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Échec de l'envoi de l'e-mail de contact.");
        }

        TempData["SuccessMessage"] = "Merci ! Votre message a bien été envoyé, nous vous répondons sous 48 h ouvrées.";
        return RedirectToAction(nameof(Contact));
    }
}
