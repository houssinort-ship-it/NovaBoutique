using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Controllers;

/// <summary>Favoris du client : page « Mes favoris » et bascule AJAX depuis les cartes et la fiche.</summary>
[Authorize]
public class WishlistController : Controller
{
    private readonly IWishlistService wishlistService;
    private readonly UserManager<IdentityUser> userManager;

    public WishlistController(IWishlistService wishlistService, UserManager<IdentityUser> userManager)
    {
        this.wishlistService = wishlistService;
        this.userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var products = await wishlistService.GetForUserAsync(userId, cancellationToken);
        return View(products);
    }

    /// <summary>Bascule un favori et renvoie l'état (ajouté ?) et le nouveau compteur.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int productId, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Json(new { added = false, count = 0, error = "auth" });
        }

        var added = await wishlistService.ToggleAsync(userId, productId, cancellationToken);
        var count = await wishlistService.CountAsync(userId, cancellationToken);

        return Json(new
        {
            added,
            count,
            message = added ? "Ajouté à vos favoris." : "Retiré de vos favoris."
        });
    }
}
