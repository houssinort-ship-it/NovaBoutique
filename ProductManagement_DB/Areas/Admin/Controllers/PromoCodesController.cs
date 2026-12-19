using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class PromoCodesController : Controller
{
    private readonly IPromoService promoService;
    private readonly IAuditService audit;

    public PromoCodesController(IPromoService promoService, IAuditService audit)
    {
        this.promoService = promoService;
        this.audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var promos = await promoService.ListAsync(cancellationToken);
        return View(promos);
    }

    [HttpGet]
    public IActionResult Create() => View(new PromoCode { StartsAt = DateTime.UtcNow.Date, EndsAt = DateTime.UtcNow.Date.AddMonths(3) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PromoCode model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var created = await promoService.CreateAsync(model, cancellationToken);
        if (created is null)
        {
            ModelState.AddModelError(nameof(PromoCode.Code), "Un code promo identique existe déjà.");
            return View(model);
        }

        await audit.LogAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, User.Identity?.Name,
            "Code promo créé", "CodePromo", created.Code, created.Code, cancellationToken);

        TempData["SuccessMessage"] = $"Code « {created.Code} » créé.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var promo = await promoService.GetAsync(id, cancellationToken);
        return promo is null ? NotFound() : View(promo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PromoCode model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ok = await promoService.UpdateAsync(model, cancellationToken);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, "Mise à jour impossible : code en double ou introuvable.");
            return View(model);
        }

        await audit.LogAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, User.Identity?.Name,
            "Code promo modifié", "CodePromo", model.Code, model.Code, cancellationToken);

        TempData["SuccessMessage"] = "Code promo mis à jour.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id, CancellationToken cancellationToken)
    {
        if (await promoService.ToggleAsync(id, cancellationToken))
        {
            await audit.LogAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, User.Identity?.Name,
                "Code promo activé/désactivé", "CodePromo", id.ToString(), null, cancellationToken);
            TempData["SuccessMessage"] = "État du code promo modifié.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        if (await promoService.DeleteAsync(id, cancellationToken))
        {
            await audit.LogAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, User.Identity?.Name,
                "Code promo supprimé", "CodePromo", id.ToString(), null, cancellationToken);
            TempData["SuccessMessage"] = "Code promo supprimé.";
        }

        return RedirectToAction(nameof(Index));
    }
}
