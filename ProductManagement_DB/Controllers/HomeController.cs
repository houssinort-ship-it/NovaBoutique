using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Controllers;

/// <summary>Accueil, tableau de bord et pages d'erreur personnalisées.</summary>
public class HomeController : Controller
{
    private readonly IDashboardService dashboardService;
    private readonly ILogger<HomeController> logger;

    public HomeController(IDashboardService dashboardService, ILogger<HomeController> logger)
    {
        this.dashboardService = dashboardService;
        this.logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // Vue d'ensemble : accessible à tous, enrichie des agrégats publics.
        var model = await dashboardService.GetAsync(cancellationToken);
        return View(model);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var model = await dashboardService.GetAsync(cancellationToken);
        return View(model);
    }

    [HttpGet]
    public IActionResult Privacy() => View();

    // La ré-exécution d'une page de statut conserve la méthode d'origine : une erreur
    // survenue pendant un POST doit donc aussi pouvoir afficher cette page.
    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS")]
    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCode(int code, string? traceId = null)
    {
        ViewData["StatusCode"] = code;
        ViewData["TraceId"] = traceId ?? Activity.Current?.Id ?? HttpContext.TraceIdentifier;

        if (code != StatusCodes.Status404NotFound && code != StatusCodes.Status500InternalServerError)
        {
            logger.LogInformation("Réponse HTTP {Code} sur {Path}.", code, HttpContext.Request.Path);
        }

        return View(code);
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
