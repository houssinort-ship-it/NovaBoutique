using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Models.Repositories;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Base commune aux contrôleurs du catalogue : alimente le menu latéral des catégories
/// et le compteur du panier pour toutes les actions GET.
/// </summary>
[Authorize]
public abstract class NovaControllerBase : Controller
{
    protected NovaControllerBase(ICategorieRepository categories)
    {
        Categories = categories;
    }

    protected ICategorieRepository Categories { get; }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpMethods.IsGet(context.HttpContext.Request.Method))
        {
            var cancellationToken = context.HttpContext.RequestAborted;
            ViewData["Categories"] = await Categories.GetAllAsync(cancellationToken);
            ViewData["CartCount"] = ListeCart.Instance.GetTotalQuantity();
        }

        await next();
    }
}
