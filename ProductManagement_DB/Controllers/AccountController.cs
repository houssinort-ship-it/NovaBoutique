using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Data;
using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Inscription, connexion, déconnexion et page « accès refusé ».
/// </summary>
public partial class AccountController : Controller
{
    private readonly UserManager<IdentityUser> userManager;
    private readonly SignInManager<IdentityUser> signInManager;
    private readonly IOrderRepository orderRepository;
    private readonly ICartService cartService;
    private readonly IOrderService orderService;
    private readonly IAddressService addressService;
    private readonly IWishlistService wishlistService;
    private readonly IEmailSender emailSender;
    private readonly ILogger<AccountController> logger;
    private readonly IConfiguration configuration;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IOrderRepository orderRepository,
        ICartService cartService,
        IOrderService orderService,
        IAddressService addressService,
        IWishlistService wishlistService,
        IEmailSender emailSender,
        IConfiguration configuration,
        ILogger<AccountController> logger)
    {
        this.userManager = userManager;
        this.signInManager = signInManager;
        this.orderRepository = orderRepository;
        this.cartService = cartService;
        this.orderService = orderService;
        this.addressService = addressService;
        this.wishlistService = wishlistService;
        this.emailSender = emailSender;
        this.configuration = configuration;
        this.logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new IdentityUser
        {
            UserName = model.Email,
            Email = model.Email
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            // Tout nouvel inscrit dispose du rôle User (consultation + commande).
            await userManager.AddToRoleAsync(user, DbSeeder.UserRole);
            await signInManager.SignInAsync(user, isPersistent: false);

            // Le panier constitué en invité rejoint le compte qui vient d'être créé.
            await cartService.MergeGuestIntoUserAsync(user.Id);

            logger.LogInformation("Nouvel utilisateur inscrit : {Email}.", model.Email);
            TempData["SuccessMessage"] = $"Bienvenue {model.Email} ! Votre compte a été créé.";
            return RedirectToAction("Index", "Product");
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        ViewData["DemoEmail"] = configuration["Seed:Users:User:Email"];
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("Connexion réussie pour {Email}.", model.Email);

            // Fusion du panier invité (session) dans le panier enregistré du compte.
            var user = await userManager.FindByEmailAsync(model.Email);
            if (user is not null)
            {
                await cartService.MergeGuestIntoUserAsync(user.Id);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "Ce compte est temporairement verrouillé après plusieurs échecs. Réessayez dans quelques minutes.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Identifiants invalides. Vérifiez votre e-mail et votre mot de passe.");
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // On fige le panier en base, puis on vide celui de la session pour ne pas
        // le laisser au visiteur suivant sur le même navigateur.
        var userId = userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(userId))
        {
            await cartService.SyncAsync(userId);
        }

        await signInManager.SignOutAsync();
        ListeCart.Instance.Clear();
        HttpContext.Session.Remove("nova.cart.ready");

        TempData["SuccessMessage"] = "Vous êtes déconnecté.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    /// <summary>Commandes de l'utilisateur connecté.</summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken = default)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var orders = await orderRepository.GetByUserAsync(user.Id, cancellationToken);
        return View(orders);
    }

    /// <summary>Détail d'une commande du client connecté (frise de suivi, annulation).</summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> OrderDetails(int id, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var order = await orderService.GetForUserAsync(id, userId, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    /// <summary>Annulation d'une commande encore « En attente ».</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var result = await orderService.CancelAsync(id, userId, cancellationToken);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Votre commande a été annulée et les articles ont été remis en stock."
            : result.Error;

        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    private static string TranslateIdentityError(IdentityError error) => error.Code switch
    {
        "DuplicateEmail" or "DuplicateUserName" => "Cette adresse e-mail est déjà utilisée.",
        "PasswordTooShort" => "Le mot de passe doit contenir au moins 6 caractères.",
        "PasswordRequiresDigit" => "Le mot de passe doit contenir au moins un chiffre.",
        "PasswordRequiresLower" => "Le mot de passe doit contenir au moins une minuscule.",
        "InvalidUserName" or "InvalidEmail" => "L'adresse e-mail n'est pas valide.",
        _ => error.Description
    };
}
