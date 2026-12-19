using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Panier et passage de commande.
/// Les réponses AJAX historiques respectent le format attendu par <c>Monscript.js</c>
/// (<c>ct</c>, <c>Quatite</c>, <c>TotalRow</c>) et ajoutent un récapitulatif normalisé
/// (sous-total, port, remise, total) pour la page panier et le mini-panier.
/// </summary>
public class PanierController : Controller
{
    private const string PromoSessionKey = "nova.promo";

    private readonly IProductRepository productRepository;
    private readonly IOrderRepository orderRepository;
    private readonly ICheckoutService checkoutService;
    private readonly ICartService cartService;
    private readonly IPromoService promoService;
    private readonly UserManager<IdentityUser> userManager;
    private readonly ILogger<PanierController> logger;

    public PanierController(
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        ICheckoutService checkoutService,
        ICartService cartService,
        IPromoService promoService,
        UserManager<IdentityUser> userManager,
        ILogger<PanierController> logger)
    {
        this.productRepository = productRepository;
        this.orderRepository = orderRepository;
        this.checkoutService = checkoutService;
        this.cartService = cartService;
        this.promoService = promoService;
        this.userManager = userManager;
        this.logger = logger;
    }

    private bool IsAuthenticated => User.Identity?.IsAuthenticated == true;

    // GET: Panier
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await BuildCartViewModelAsync(cancellationToken));
    }

    // GET: Panier/MiniCart — contenu du tiroir du panier.
    [HttpGet]
    public async Task<IActionResult> MiniCart(CancellationToken cancellationToken)
    {
        return PartialView("_MiniCart", await BuildCartViewModelAsync(cancellationToken));
    }

    // GET: Panier/Resume — récapitulatif JSON (compteur, port, remise, total).
    [HttpGet]
    public async Task<IActionResult> Resume(CancellationToken cancellationToken)
    {
        return Json(SummaryJson(await BuildCartViewModelAsync(cancellationToken)));
    }

    // GET: Panier/AddProduct/5
    [HttpGet]
    public async Task<IActionResult> AddProduct(int id, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            TempData["ErrorMessage"] = "Cet article n'existe plus dans le catalogue.";
            return RedirectToAction("Index", "Product");
        }

        if (product.QteStock <= 0)
        {
            TempData["ErrorMessage"] = $"« {product.Name} » est momentanément épuisé.";
            return RedirectToAction("Index", "Product");
        }

        ListeCart.Instance.AddItem(product);
        await SyncCartAsync(cancellationToken);
        TempData["SuccessMessage"] = $"« {product.Name} » a été ajouté à votre panier.";

        return View(await BuildCartViewModelAsync(cancellationToken));
    }

    // POST: Panier/Ajouter — ajout depuis la fiche article (repli sans JavaScript).
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ajouter(int productId, int quantity, string? slug, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            TempData["ErrorMessage"] = "Cet article n'existe plus dans le catalogue.";
            return RedirectToAction("Index", "Product");
        }

        var retour = string.IsNullOrWhiteSpace(slug)
            ? Url.Action("Index", "Product")!
            : Url.Action("Details", "Boutique", new { slug })!;

        if (product.QteStock <= 0)
        {
            TempData["ErrorMessage"] = $"« {product.Name} » est épuisé : la commande n'est plus possible.";
            return Redirect(retour);
        }

        var demandee = Math.Max(1, quantity);
        if (demandee > product.QteStock)
        {
            TempData["ErrorMessage"] = $"Quantité maximale atteinte : il ne reste que {product.QteStock} unité(s) de « {product.Name} ».";
            demandee = product.QteStock;
        }

        ListeCart.Instance.SetItemQuantity(product, demandee);
        await SyncCartAsync(cancellationToken);
        TempData["SuccessMessage"] = demandee == 1
            ? $"« {product.Name} » a été ajouté à votre panier."
            : $"{demandee} × « {product.Name} » ont été ajoutés à votre panier.";

        return RedirectToAction("Index", "Panier");
    }

    // POST: Panier/AjouterAjax — ajout depuis la fiche article en JavaScript.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AjouterAjax(int productId, int quantity, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return Json(new { ok = false, message = "Cet article n'existe plus dans le catalogue." });
        }

        if (product.QteStock <= 0)
        {
            return Json(new { ok = false, message = $"« {product.Name} » est épuisé." });
        }

        var existing = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == productId)?.quantite ?? 0;
        var wanted = existing + Math.Max(1, quantity);
        var limited = wanted > product.QteStock;
        var applied = Math.Min(wanted, product.QteStock);

        ListeCart.Instance.SetItemQuantity(product, applied);
        await SyncCartAsync(cancellationToken);

        var vm = await BuildCartViewModelAsync(cancellationToken);
        return Json(new
        {
            ok = true,
            limited,
            message = limited
                ? $"Quantité maximale atteinte : {product.QteStock} unité(s) de « {product.Name} » disponibles."
                : $"« {product.Name} » a été ajouté à votre panier.",
            summary = SummaryJson(vm)
        });
    }

    // POST: Panier/PlusProduct
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> PlusProduct(int id, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Json(new { ct = 0 });
        }

        var line = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == id);

        if (line is not null && line.quantite >= product.QteStock)
        {
            var current = await BuildCartViewModelAsync(cancellationToken);
            return Json(new
            {
                ct = 0,
                message = $"Quantité maximale atteinte : {product.QteStock} unité(s) de « {product.Name} » disponibles.",
                Total = current.Total,
                Quatite = line.quantite,
                TotalRow = line.TotalPrice,
                summary = SummaryJson(current)
            });
        }

        ListeCart.Instance.AddItem(product);
        await SyncCartAsync(cancellationToken);
        line = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == id);
        var vm = await BuildCartViewModelAsync(cancellationToken);

        return Json(new
        {
            ct = line is null ? 0 : 1,
            Total = vm.Total,
            Quatite = line?.quantite ?? 0,
            TotalRow = line?.TotalPrice ?? 0f,
            summary = SummaryJson(vm)
        });
    }

    // POST: Panier/MinusProduct
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> MinusProduct(int id, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Json(new { ct = 0 });
        }

        ListeCart.Instance.SetLessOneItem(product);
        await SyncCartAsync(cancellationToken);
        var line = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == id);
        var vm = await BuildCartViewModelAsync(cancellationToken);

        return Json(new
        {
            ct = line is null ? 0 : 1,
            Total = vm.Total,
            Quatite = line?.quantite ?? 0,
            TotalRow = line?.TotalPrice ?? 0f,
            summary = SummaryJson(vm)
        });
    }

    // POST: Panier/RemoveProduct
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> RemoveProduct(int id, CancellationToken cancellationToken)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is not null)
        {
            ListeCart.Instance.RemoveItem(product);
        }

        await SyncCartAsync(cancellationToken);
        var vm = await BuildCartViewModelAsync(cancellationToken);
        return Json(new { ct = 1, summary = SummaryJson(vm) });
    }

    // POST: Panier/AppliquerCode — applique un code promo au panier.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AppliquerCode(string? code, CancellationToken cancellationToken)
    {
        var subtotal = ListeCart.Instance.GetSubTotal();
        var result = await promoService.ValidateAsync(code, subtotal, userManager.GetUserId(User), cancellationToken);

        if (result.IsApplied && result.Code is not null)
        {
            HttpContext.Session.SetString(PromoSessionKey, result.Code);
            TempData["SuccessMessage"] = $"Code « {result.Code} » appliqué : {result.Discount:0.00} TND de remise.";
        }
        else
        {
            HttpContext.Session.Remove(PromoSessionKey);
            TempData["ErrorMessage"] = result.Error ?? "Ce code promo n'est pas valable.";
        }

        return RedirectToAction(nameof(Index));
    }

    // POST: Panier/RetirerCode — retire le code promo en cours.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RetirerCode()
    {
        HttpContext.Session.Remove(PromoSessionKey);
        TempData["SuccessMessage"] = "Le code promo a été retiré.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Panier/Checkout
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Checkout(CancellationToken cancellationToken)
    {
        if (ListeCart.Instance.Items.Count == 0)
        {
            TempData["ErrorMessage"] = "Votre panier est vide : ajoutez un article avant de commander.";
            return RedirectToAction(nameof(Index));
        }

        var user = await userManager.GetUserAsync(User);
        var cart = await BuildCartViewModelAsync(cancellationToken);

        var model = new OrderViewModel
        {
            CustomerName = user?.UserName ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            Governorate = "Tunis",
            PaymentMethod = "CashOnDelivery"
        };
        ApplyCartToCheckoutModel(model, cart);
        await EnrichAvailabilityAsync(model, cancellationToken);
        return View(model);
    }

    // POST: Panier/Checkout
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(OrderViewModel model, CancellationToken cancellationToken)
    {
        if (ListeCart.Instance.Items.Count == 0)
        {
            TempData["ErrorMessage"] = "Votre panier est vide : ajoutez un article avant de commander.";
            return RedirectToAction(nameof(Index));
        }

        var cart = await BuildCartViewModelAsync(cancellationToken);

        if (!ModelState.IsValid)
        {
            // Les articles et les montants proviennent toujours du panier, jamais du formulaire.
            ApplyCartToCheckoutModel(model, cart);
            await EnrichAvailabilityAsync(model, cancellationToken);
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            TempData["ErrorMessage"] = "Utilisateur non authentifié.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Checkout)) });
        }

        var request = new CheckoutRequest(
            CustomerName: model.CustomerName,
            Phone: NormalizePhone(model.Phone),
            Email: model.Email,
            Address: model.Address,
            City: model.City,
            Governorate: model.Governorate,
            Notes: model.Notes,
            PaymentMethod: model.PaymentMethod,
            UserId: user.Id,
            Shipping: cart.Shipping,
            Discount: cart.Discount,
            PromoCode: cart.PromoCode);

        var result = await checkoutService.PlaceOrderAsync(request, ListeCart.Instance.Items.ToList(), cancellationToken);

        if (!result.Success || result.Order is null)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Une erreur est survenue. Veuillez vérifier les informations.");
            ApplyCartToCheckoutModel(model, cart);
            await EnrichAvailabilityAsync(model, cancellationToken);
            return View(model);
        }

        // Le panier n'est vidé qu'une fois la commande enregistrée.
        ListeCart.Instance.Clear();
        HttpContext.Session.Remove(PromoSessionKey);
        await cartService.ClearUserCartAsync(user.Id, cancellationToken);
        logger.LogInformation("Commande {OrderNumber} validée depuis le panier ({Total} TND).", result.Order.OrderNumber, result.Order.TotalAmount);
        TempData["SuccessMessage"] = $"Votre commande {result.Order.OrderNumber} a été enregistrée.";

        return RedirectToAction(nameof(Confirmation), new { orderId = result.Order.Id });
    }

    // GET: Panier/Confirmation/5
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Confirmation(int orderId, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        // Un client ne peut consulter que ses propres commandes.
        var user = await userManager.GetUserAsync(User);
        var isOwner = user is not null && string.Equals(order.UserId, user.Id, StringComparison.Ordinal);
        if (!isOwner && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        return View(order);
    }

    /// <summary>Enregistre le panier de session en base pour un utilisateur connecté.</summary>
    private async Task SyncCartAsync(CancellationToken cancellationToken)
    {
        if (!IsAuthenticated)
        {
            return;
        }

        var userId = userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(userId))
        {
            await cartService.SyncAsync(userId, cancellationToken);
        }
    }

    /// <summary>Construit le panier courant avec port, remise et total.</summary>
    private async Task<PanierViewModel> BuildCartViewModelAsync(CancellationToken cancellationToken)
    {
        var subtotal = ListeCart.Instance.GetSubTotal();
        var shipping = CartPricing.ShippingFor(subtotal);

        var appliedCode = HttpContext.Session.GetString(PromoSessionKey);
        var promo = await promoService.ValidateAsync(appliedCode, subtotal, userManager.GetUserId(User), cancellationToken);

        string? promoMessage = null;
        if (!string.IsNullOrWhiteSpace(appliedCode) && !promo.IsApplied)
        {
            // Le code saisi n'est plus valable (panier modifié, expiration…) : on le retire.
            HttpContext.Session.Remove(PromoSessionKey);
            promoMessage = promo.Error;
        }

        var discount = promo.IsApplied ? promo.Discount : 0f;
        var grandTotal = MathF.Max(0f, subtotal - discount) + shipping;

        return new PanierViewModel
        {
            Items = ListeCart.Instance.Items.ToList(),
            Total = subtotal,
            TotalQuantity = ListeCart.Instance.GetTotalQuantity(),
            Shipping = shipping,
            Discount = discount,
            GrandTotal = grandTotal,
            PromoCode = promo.IsApplied ? promo.Code : null,
            PromoApplied = promo.IsApplied,
            PromoMessage = promoMessage
        };
    }

    private static object SummaryJson(PanierViewModel vm) => new
    {
        count = vm.TotalQuantity,
        subtotal = vm.Total,
        shipping = vm.Shipping,
        discount = vm.Discount,
        total = vm.GrandTotal,
        freeShipping = vm.FreeShipping
    };

    /// <summary>Recopie les lignes et montants du panier dans le formulaire (jamais depuis la requête).</summary>
    private static void ApplyCartToCheckoutModel(OrderViewModel model, PanierViewModel cart)
    {
        model.CartItems = cart.Items.Select(item => new CartItemViewModel
        {
            ProductId = item.ProductId,
            ProductName = item.Description,
            Quantity = item.quantite,
            Price = item.UnitPrice
        }).ToList();
        model.Subtotal = cart.Total;
        model.Shipping = cart.Shipping;
        model.Discount = cart.Discount;
        model.PromoCode = cart.PromoCode;
        model.TotalAmount = cart.GrandTotal;
    }

    private static string NormalizePhone(string phone) =>
        phone.Replace(" ", string.Empty).Replace(".", string.Empty).Replace("-", string.Empty).Trim();

    /// <summary>Signale dans le formulaire les lignes dont le stock a changé entre-temps.</summary>
    private async Task EnrichAvailabilityAsync(OrderViewModel model, CancellationToken cancellationToken)
    {
        foreach (var line in model.CartItems)
        {
            var product = await productRepository.GetByIdAsync(line.ProductId, cancellationToken);
            if (product is not null && product.QteStock < line.Quantity)
            {
                ModelState.AddModelError(
                    string.Empty,
                    product.QteStock <= 0
                        ? $"« {product.Name} » est désormais épuisé : retirez-le de votre panier."
                        : $"« {product.Name} » n'est disponible qu'en {product.QteStock} unité(s).");
            }
        }
    }
}
