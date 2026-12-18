using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Gestion des catégories : consultation publique, écriture réservée à Admin/Manager.
/// </summary>
[Authorize]
public class CategoryController : NovaControllerBase
{
    private readonly ICategorieRepository CategRepository;
    private readonly ICatalogService catalogService;
    private readonly ILogger<CategoryController> logger;

    public CategoryController(
        ICategorieRepository categRepository,
        ICatalogService catalogService,
        ILogger<CategoryController> logger)
        : base(categRepository)
    {
        CategRepository = categRepository;
        this.catalogService = catalogService;
        this.logger = logger;
    }

    // GET: Category
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var categories = await CategRepository.GetAllAsync(cancellationToken);
        var counts = await CategRepository.GetProductCountsAsync(cancellationToken);

        var model = categories
            .Select(c => new CategoryFormViewModel
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                ProductCount = counts.TryGetValue(c.CategoryId, out var count) ? count : 0
            })
            .ToList();

        return View(model);
    }

    // GET: Category/Details/5
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var category = await CategRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        ViewData["ProductCount"] = await CategRepository.CountProductsAsync(id, cancellationToken);
        return View(category);
    }

    // GET: Category/Create
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    // POST: Category/Create
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await catalogService.CreateCategoryAsync(model.CategoryName, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.CategoryName), result.Message ?? "Création impossible.");
            return View(model);
        }

        TempData["SuccessMessage"] = $"La catégorie « {model.CategoryName.Trim()} » a été créée.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Category/Edit/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var category = await CategRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        return View(new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            ProductCount = await CategRepository.CountProductsAsync(id, cancellationToken)
        });
    }

    // POST: Category/Edit/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (id != model.CategoryId)
        {
            logger.LogWarning("Tentative de modification de la catégorie {Id} avec un identifiant différent ({ModelId}).", id, model.CategoryId);
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.ProductCount = await CategRepository.CountProductsAsync(id, cancellationToken);
            return View(model);
        }

        var result = await catalogService.UpdateCategoryAsync(id, model.CategoryName, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(nameof(model.CategoryName), result.Message ?? "Mise à jour impossible.");
            model.ProductCount = await CategRepository.CountProductsAsync(id, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = $"La catégorie « {model.CategoryName.Trim()} » a été mise à jour.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Category/Delete/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var category = await CategRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        ViewData["ProductCount"] = await CategRepository.CountProductsAsync(id, cancellationToken);
        return View(new CategoryFormViewModel
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            ProductCount = await CategRepository.CountProductsAsync(id, cancellationToken)
        });
    }

    // POST: Category/Delete/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var result = await catalogService.DeleteCategoryAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Message ?? "Suppression impossible.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "La catégorie a été supprimée.";
        return RedirectToAction(nameof(Index));
    }
}
