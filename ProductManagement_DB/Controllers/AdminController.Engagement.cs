using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Modération des avis et demandes « me prévenir du retour ».
/// Accès réservé au rôle Admin (attribut posé sur la déclaration principale).
/// </summary>
public partial class AdminController
{
    [HttpGet]
    public async Task<IActionResult> Reviews([FromServices] IReviewService reviewService, CancellationToken cancellationToken)
    {
        ViewData["Pending"] = await reviewService.GetPendingAsync(cancellationToken);
        ViewData["All"] = await reviewService.GetAllAsync(cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveReview(int id, [FromServices] IReviewService reviewService, CancellationToken cancellationToken)
    {
        var result = await reviewService.ApproveAsync(id, cancellationToken);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Avis publié."
            : result.Error;
        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectReview(int id, [FromServices] IReviewService reviewService, CancellationToken cancellationToken)
    {
        var result = await reviewService.RejectAsync(id, cancellationToken);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Success
            ? "Avis supprimé."
            : result.Error;
        return RedirectToAction(nameof(Reviews));
    }

    [HttpGet]
    public async Task<IActionResult> StockNotifications([FromServices] IStockNotificationService stockNotifications, CancellationToken cancellationToken)
    {
        var requests = await stockNotifications.ListAsync(cancellationToken);
        return View(requests);
    }
}
