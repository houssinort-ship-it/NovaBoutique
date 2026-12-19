using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Vitrine publique : la fiche article adressable (/boutique/lampe-de-table-alba).
/// Le contrôleur reste mince, la lecture est faite par <see cref="IShopService"/>.
/// </summary>
public class BoutiqueController : NovaControllerBase
{
    private readonly IShopService shopService;

    public BoutiqueController(IShopService shopService, ICategorieRepository categories)
        : base(categories)
    {
        this.shopService = shopService;
    }

    // GET: /boutique/{slug}
    [AllowAnonymous]
    [HttpGet("/boutique/{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken cancellationToken)
    {
        var canonicalUrl = $"{Request.Scheme}://{Request.Host}/boutique/{(slug ?? string.Empty).Trim()}";

        var model = await shopService.GetDetailAsync(slug ?? string.Empty, canonicalUrl, cancellationToken);
        if (model is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ViewData["Title"] = "Article introuvable";
            return View("~/Views/Shared/NotFound.cshtml");
        }

        ViewData["Title"] = model.Product.Name;
        ViewData["MetaDescription"] = BuildDescription(model.Product.Name, model.CategoryName, model.Product.Description);

        return View(model);
    }

    /// <summary>Meta description courte : 160 caractères utiles, jamais coupés au milieu d'un mot.</summary>
    private static string BuildDescription(string name, string category, string? description)
    {
        var text = string.IsNullOrWhiteSpace(description)
            ? $"{name}, {category.ToLowerInvariant()} de la sélection NØVA. Livraison en Tunisie sous 48 h."
            : description;

        text = text.Replace('\n', ' ').Replace('\r', ' ').Trim();

        return text.Length <= 160
            ? text
            : text[..157].TrimEnd(' ', ',', '.', ';', ':') + "…";
    }
}
