using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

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

    // GET: /boutique?q=&famille=&prix_min=&prix_max=&dispo=&tri=&page=
    [AllowAnonymous]
    [HttpGet("/boutique")]
    public async Task<IActionResult> Index(
        string? q,
        string? famille,
        string? prix_min,
        string? prix_max,
        string? dispo,
        string? note,
        string? tri,
        int? page,
        CancellationToken cancellationToken)
    {
        var query = CatalogueQuery.FromRouteValues(new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["q"] = q,
            ["famille"] = famille,
            ["prix_min"] = prix_min,
            ["prix_max"] = prix_max,
            ["dispo"] = dispo,
            ["note"] = note,
            ["tri"] = tri,
            ["page"] = page?.ToString(CultureInfo.InvariantCulture)
        });

        var model = await shopService.GetCatalogueAsync(query, cancellationToken);

        ViewData["Title"] = model.FamilyName is null ? "Le catalogue" : model.FamilyName;
        ViewData["MetaDescription"] = BuildCatalogueDescription(model);
        ViewData["CanonicalUrl"] = $"{Request.Scheme}://{Request.Host}{model.Query.ToUrl()}";

        return View(model);
    }

    // GET: /boutique/suggestions?q=lin — autocomplétion du champ de recherche.
    [AllowAnonymous]
    [HttpGet("/boutique/suggestions")]
    public async Task<IActionResult> Suggestions(string? q, CancellationToken cancellationToken)
    {
        var suggestions = await shopService.SuggestAsync(q, 6, cancellationToken);
        return Json(suggestions);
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

    /// <summary>Description de la page catalogue, adaptée à la famille et aux filtres en cours.</summary>
    private static string BuildCatalogueDescription(CatalogueViewModel model)
    {
        var scope = model.FamilyName is null
            ? "tout le catalogue"
            : $"la famille {model.FamilyName.ToLowerInvariant()}";

        var text = $"Découvrez {scope} NØVA : {model.TotalCount} pièces en stock, fabriquées en petites séries à Tunis. Livraison sous 48 h en Tunisie.";

        return text.Length <= 160 ? text : text[..157].TrimEnd(' ', ',', '.', ';', ':') + "…";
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
