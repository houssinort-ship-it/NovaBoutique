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
/// Les actions renvoient du JSON au format attendu par <c>Monscript.js</c>
/// (<c>ct</c>, <c>Total</c>, <c>Quatite</c>, <c>TotalRow</c>).
/// </summary>
public class PanierController : Controller
{
    private readonly IProductRepository productRepository;
    private readonly IOrderRepository orderRepository;
    private readonly ICheckoutService checkoutService;
    private readonly UserManager<IdentityUser> userManager;
    private readonly ILogger<PanierController> logger;

    public PanierController(
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        ICheckoutService checkoutService,
        UserManager<IdentityUser> userManager,
        ILogger<PanierController> logger)
    {
        this.productRepository = productRepository;
        this.orderRepository = orderRepository;
        this.checkoutService = checkoutService;
        this.userManager = userManager;
        this.logger = logger;
    }

    // GET: Panier
    [HttpGet]
    public IActionResult Index()
    {
        return View(BuildCartViewModel());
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
        TempData["SuccessMessage"] = $"« {product.Name} » a été ajouté à votre panier.";

        // La vue AddProduct présente le panier mis à jour.
        return View(BuildCartViewModel());
    }

    // POST: Panier/Ajouter — ajout depuis la fiche article avec une quantité choisie.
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
            TempData["ErrorMessage"] = $"Il ne reste que {product.QteStock} unité(s) de « {product.Name} ».";
            demandee = product.QteStock;
        }

        ListeCart.Instance.SetItemQuantity(product, demandee);
        TempData["SuccessMessage"] = demandee == 1
            ? $"« {product.Name} » a été ajouté à votre panier."
            : $"{demandee} × « {product.Name} » ont été ajoutés à votre panier.";

        return RedirectToAction("Index", "Panier");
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

        // Ne jamais dépasser le stock disponible.
        if (line is not null && line.quantite >= product.QteStock)
        {
            return Json(new
            {
                ct = 0,
                message = $"Stock maximum atteint pour « {product.Name} » ({product.QteStock} unité(s)).",
                Total = ListeCart.Instance.GetSubTotal(),
                Quatite = line.quantite,
                TotalRow = line.TotalPrice
            });
        }

        ListeCart.Instance.AddItem(product);
        line = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == id);

        return Json(new
        {
            ct = line is null ? 0 : 1,
            Total = ListeCart.Instance.GetSubTotal(),
            Quatite = line?.quantite ?? 0,
            TotalRow = line?.TotalPrice ?? 0f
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
        var line = ListeCart.Instance.Items.FirstOrDefault(i => i.ProductId == id);

        if (line is null)
        {
            return Json(new
            {
                ct = 0,
                Total = ListeCart.Instance.GetSubTotal(),
                Quatite = 0,
                TotalRow = 0f
            });
        }

        return Json(new
        {
            ct = 1,
            Total = ListeCart.Instance.GetSubTotal(),
            Quatite = line.quantite,
            TotalRow = line.TotalPrice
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

        return Json(new
        {
            ct = 1,
            Total = ListeCart.Instance.GetSubTotal()
        });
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

        var model = BuildOrderViewModel();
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

        if (!ModelState.IsValid)
        {
            // Les articles et le montant proviennent toujours du panier, jamais du formulaire.
            model.CartItems = BuildOrderViewModel().CartItems;
            model.TotalAmount = ListeCart.Instance.GetSubTotal();
            await EnrichAvailabilityAsync(model, cancellationToken);
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            TempData["ErrorMessage"] = "Utilisateur non authentifié.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Checkout)) });
        }

        var result = await checkoutService.PlaceOrderAsync(
            customerName: user.UserName ?? user.Email ?? "Client",
            email: user.Email ?? string.Empty,
            userId: user.Id,
            address: model.Address,
            paymentMethod: model.PaymentMethod,
            cartLines: ListeCart.Instance.Items.ToList(),
            cancellationToken: cancellationToken);

        if (!result.Success || result.Order is null)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Une erreur est survenue. Veuillez vérifier les informations.");
            model.CartItems = BuildOrderViewModel().CartItems;
            model.TotalAmount = ListeCart.Instance.GetSubTotal();
            await EnrichAvailabilityAsync(model, cancellationToken);
            return View(model);
        }

        // Le panier n'est vidé qu'une fois la commande enregistrée.
        ListeCart.Instance.Clear();
        logger.LogInformation("Commande {OrderId} validée depuis le panier ({Total} TND).", result.Order.Id, result.Order.TotalAmount);
        TempData["SuccessMessage"] = "Votre commande a été passée avec succès.";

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

    private PanierViewModel BuildCartViewModel()
    {
        return new PanierViewModel
        {
            Items = ListeCart.Instance.Items,
            Total = ListeCart.Instance.GetSubTotal(),
            TotalQuantity = ListeCart.Instance.GetTotalQuantity()
        };
    }

    private OrderViewModel BuildOrderViewModel()
    {
        return new OrderViewModel
        {
            CartItems = ListeCart.Instance.Items
                .Select(item => new CartItemViewModel
                {
                    ProductId = item.ProductId,
                    ProductName = item.Description,
                    Quantity = item.quantite,
                    Price = item.UnitPrice
                })
                .ToList(),
            TotalAmount = ListeCart.Instance.GetSubTotal()
        };
    }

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
