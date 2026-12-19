using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Filters;
using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Infrastructure;

/// <summary>
/// Recharge le panier enregistré d'un utilisateur connecté au premier accès de sa session.
/// Évite qu'un client retrouve un panier vide sur un nouvel appareil ou après expiration de session.
/// </summary>
public sealed class CartHydrationFilter : IAsyncActionFilter
{
    private const string ReadyKey = "nova.cart.ready";

    private readonly ICartService cartService;

    public CartHydrationFilter(ICartService cartService)
    {
        this.cartService = cartService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;

        if (http.User?.Identity?.IsAuthenticated == true)
        {
            try
            {
                var session = http.Session;
                if (session.GetString(ReadyKey) is null)
                {
                    if (ListeCart.Instance.Items.Count == 0)
                    {
                        var userId = http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                        if (!string.IsNullOrEmpty(userId))
                        {
                            await cartService.HydrateAsync(userId, http.RequestAborted);
                        }
                    }

                    session.SetString(ReadyKey, "1");
                }
            }
            catch (InvalidOperationException)
            {
                // Session non disponible (tests d'intégration sans session) : on ignore.
            }
        }

        await next();
    }
}
