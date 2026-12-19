using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Vitrine publique : catalogue, fiche article, suggestions, avis et « me prévenir du retour ».
/// Le contrôleur reste mince, la lecture est faite par les services.
/// </summary>
public class BoutiqueController : NovaControllerBase
{
    private readonly IShopService shopService;
    private readonly IReviewService reviewService;
    private readonly IWishlistService wishlistService;
    private readonly IStockNotificationService stockNotifications;
    private readonly UserManager<IdentityUser> userManager;
    private readonly AppDbContext context;

    public BoutiqueController(
        IShopService shopService,
        ICategorieRepository categories,
        IReviewService reviewService,
        IWishlistService wishlistService,
        IStockNotificationService stockNotifications,
        UserManager<IdentityUser> userManager,
        AppDbContext context)
        : base(categories)
    {
        this.shopService = shopService;
        this.reviewService = reviewService;
        this.wishlistService = wishlistService;
        this.stockNotifications = stockNotifications;
        this.userManager = userManager;
        this.context = context;
    }

    // GET: /boutique?q=&famille=&prix_min=&prix_max=&dispo=&note=&tri=&page=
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

        var productId = model.Product.ProductId;

        // Avis publics (approuvés).
        model.Reviews = await reviewService.GetForProductAsync(productId, cancellationToken);

        // Favoris et droit de laisser un avis pour un client connecté.
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = userManager.GetUserId(User);
            if (!string.IsNullOrEmpty(userId))
            {
                model.IsInWishlist = await wishlistService.IsInWishlistAsync(userId, productId, cancellationToken);
                model.HasReviewed = await reviewService.HasReviewedAsync(userId, productId, cancellationToken);
                model.CanReview = !model.HasReviewed && await reviewService.HasPurchasedAsync(userId, productId, cancellationToken);
            }
        }

        // Articles vus récemment (cookie) : on lit l'historique puis on y ajoute l'article courant.
        var previousCookie = Request.Cookies[RecentlyViewed.CookieName];
        var recentIds = RecentlyViewed.Read(previousCookie)
            .Where(id => id != productId)
            .Take(4)
            .ToList();

        if (recentIds.Count > 0)
        {
            var loaded = await context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => recentIds.Contains(p.ProductId))
                .ToListAsync(cancellationToken);

            model.RecentlyViewed = recentIds
                .Select(id => loaded.FirstOrDefault(p => p.ProductId == id))
                .Where(p => p is not null)
                .Select(p => p!)
                .ToList();
        }

        Response.Cookies.Append(
            RecentlyViewed.CookieName,
            RecentlyViewed.Push(previousCookie, productId),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(30),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax
            });

        ViewData["Title"] = model.Product.Name;
        ViewData["MetaDescription"] = BuildDescription(model.Product.Name, model.CategoryName, model.Product.Description);

        return View(model);
    }

    // POST: /boutique/avis — dépôt d'un avis (acheteur vérifié, modération).
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Avis(int productId, int rating, string? comment, string? slug, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await reviewService.AddAsync(userId, productId, rating, comment, cancellationToken);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Merci ! Votre avis sera publié après validation par la boutique."
            : result.Error;

        return RedirectToDetail(slug);
    }

    // POST: /boutique/prevenir — demande « me prévenir du retour » pour un article épuisé.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NotifierRetour(int productId, string? email, string? slug, CancellationToken cancellationToken)
    {
        string? address = email;
        string? userId = null;

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(User);
            address = user?.Email ?? email;
            userId = user?.Id;
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            TempData["ErrorMessage"] = "Indiquez une adresse e-mail valide pour être prévenu.";
            return RedirectToDetail(slug);
        }

        var added = await stockNotifications.SubscribeAsync(productId, address!, userId, cancellationToken);
        TempData[added ? "SuccessMessage" : "ErrorMessage"] = added
            ? "Merci ! Nous vous préviendrons dès le retour en stock de cet article."
            : "Cette adresse e-mail est déjà enregistrée pour cet article.";

        return RedirectToDetail(slug);
    }

    private IActionResult RedirectToDetail(string? slug) =>
        string.IsNullOrWhiteSpace(slug)
            ? RedirectToAction(nameof(Index))
            : Redirect($"/boutique/{slug}");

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
