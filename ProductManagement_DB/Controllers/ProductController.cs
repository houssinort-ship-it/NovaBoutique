using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Gestion des articles : liste publique paginée et filtrée, CRUD réservé
/// aux rôles Admin et Manager.
/// </summary>
[Authorize]
public class ProductController : NovaControllerBase
{
    /// <summary>Nombre d'articles affichés par page.</summary>
    private const int DefaultPageSize = 4;

    private readonly IProductRepository ProductRepository;
    private readonly ICatalogService catalogService;
    private readonly IProductQueryService queryService;
    private readonly IImageStorageService imageStorage;
    private readonly IProductExportService exportService;
    private readonly AppDbContext context;
    private readonly ILogger<ProductController> logger;

    public ProductController(
        IProductRepository ProdRepository,
        ICategorieRepository categRepository,
        ICatalogService catalogService,
        IProductQueryService queryService,
        IImageStorageService imageStorage,
        IProductExportService exportService,
        AppDbContext context,
        ILogger<ProductController> logger)
        : base(categRepository)
    {
        ProductRepository = ProdRepository;
        this.catalogService = catalogService;
        this.queryService = queryService;
        this.imageStorage = imageStorage;
        this.exportService = exportService;
        this.context = context;
        this.logger = logger;
    }

    // GET: Product/Index?categoryId=1&page=1
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(
        int? categoryId,
        int page = 1,
        string? search = null,
        float? minPrice = null,
        float? maxPrice = null,
        string? availability = "all",
        string? sort = "name",
        CancellationToken cancellationToken = default)
    {
        var model = new ProductIndexViewModel
        {
            CategoryId = categoryId,
            PageActuelle = page < 1 ? 1 : page,
            Search = search,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Availability = string.IsNullOrWhiteSpace(availability) ? "all" : availability,
            Sort = string.IsNullOrWhiteSpace(sort) ? "name" : sort
        };

        var result = await queryService.SearchAsync(model, DefaultPageSize, cancellationToken);

        // Menu latéral : les catégories sont également exposées dans ViewData.
        ViewData["Categories"] = result.Categories;
        ViewData["CategoryId"] = categoryId;
        ViewData["Search"] = search;

        return View(result);
    }

    // GET: Product/Search?val=...
    [AllowAnonymous]
    [HttpGet]
    public Task<IActionResult> Search(string? val, int page = 1, CancellationToken cancellationToken = default)
    {
        return Index(categoryId: null, page: page, search: val, cancellationToken: cancellationToken);
    }

    // GET: Product/Details/5
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var product = await ProductRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        // La fiche publique vit sur /boutique/{slug} ; l'ancienne adresse y mène toujours.
        if (!string.IsNullOrWhiteSpace(product.Slug))
        {
            return RedirectToAction("Details", "Boutique", new { slug = product.Slug });
        }

        return View(product);
    }

    // GET: Product/Create
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        await PopulateCategoriesAsync(null, cancellationToken);
        return View(new CreateViewModel());
    }

    // POST: Product/Create
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
            return View(model);
        }

        string? fileName = null;
        if (model.ImagePath is not null)
        {
            var saved = await imageStorage.SaveAsync(model.ImagePath, cancellationToken);
            if (!saved.Success)
            {
                ModelState.AddModelError(nameof(model.ImagePath), saved.Error!);
                await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
                return View(model);
            }

            fileName = saved.FileName;
        }

        var newProduct = new Product
        {
            Name = model.Name,
            Price = model.Price,
            QteStock = model.QteStock,
            StockAlertThreshold = model.StockAlertThreshold,
            CategoryId = model.CategoryId,
            Image = fileName
        };

        var result = await catalogService.CreateProductAsync(newProduct, cancellationToken);
        if (!result.Succeeded)
        {
            imageStorage.Delete(fileName);
            ModelState.AddModelError(string.Empty, result.Message ?? "Création impossible.");
            await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = $"L'article « {newProduct.Name} » a été ajouté au catalogue.";
        return RedirectToAction(nameof(Details), new { id = newProduct.ProductId });
    }

    // GET: Product/Edit/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var product = await ProductRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await PopulateCategoriesAsync(product.CategoryId, cancellationToken);

        var model = new EditViewModel
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Price = product.Price,
            QteStock = product.QteStock,
            StockAlertThreshold = product.StockAlertThreshold,
            CategoryId = product.CategoryId,
            ExistingImagePath = product.Image
        };

        ViewData["Gallery"] = await context.ProductImages
            .AsNoTracking()
            .Where(i => i.ProductId == id)
            .OrderBy(i => i.Position)
            .ToListAsync(cancellationToken);

        return View(model);
    }

    // POST: Product/Edit/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
            return View(model);
        }

        var product = await ProductRepository.GetByIdAsync(model.ProductId, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var currentImage = product.Image;
        var imageChanged = false;

        if (model.ImagePath is not null)
        {
            var saved = await imageStorage.SaveAsync(model.ImagePath, cancellationToken);
            if (!saved.Success)
            {
                ModelState.AddModelError(nameof(model.ImagePath), saved.Error!);
                await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
                return View(model);
            }

            product.Image = saved.FileName;
            imageChanged = true;
        }

        product.Name = model.Name;
        product.Price = model.Price;
        product.QteStock = model.QteStock;
        product.StockAlertThreshold = model.StockAlertThreshold;
        product.CategoryId = model.CategoryId;

        var result = await catalogService.UpdateProductAsync(product, cancellationToken);
        if (!result.Succeeded)
        {
            if (imageChanged)
            {
                imageStorage.Delete(product.Image);
            }

            ModelState.AddModelError(string.Empty, result.Message ?? "Mise à jour impossible.");
            await PopulateCategoriesAsync(model.CategoryId, cancellationToken);
            return View(model);
        }

        // L'ancienne image n'est supprimée qu'une fois la mise à jour validée.
        if (imageChanged)
        {
            imageStorage.Delete(currentImage);
        }

        TempData["SuccessMessage"] = $"L'article « {product.Name} » a été mis à jour.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Product/Delete/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var product = await ProductRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        // La fiche publique vit sur /boutique/{slug} ; l'ancienne adresse y mène toujours.
        if (!string.IsNullOrWhiteSpace(product.Slug))
        {
            return RedirectToAction("Details", "Boutique", new { slug = product.Slug });
        }

        return View(product);
    }

    // POST: Product/Delete/5
    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken = default)
    {
        var product = await ProductRepository.GetByIdAsync(id, cancellationToken);
        var result = await catalogService.DeleteProductAsync(id, cancellationToken);

        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Message ?? "Suppression impossible.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = product is null
            ? "L'article a été supprimé du catalogue."
            : $"L'article « {product.Name} » a été supprimé du catalogue.";

        return RedirectToAction(nameof(Index));
    }

    // GET: Product/ExportCsv
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> ExportCsv(CancellationToken cancellationToken = default)
    {
        var bytes = await exportService.ToCsvAsync(cancellationToken);
        logger.LogInformation("Export CSV du catalogue ({Size} octets).", bytes.Length);
        return File(bytes, "text/csv", $"articles-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }

    // GET: Product/ExportExcel
    [Authorize(Roles = "Admin,Manager")]
    [HttpGet]
    public async Task<IActionResult> ExportExcel(CancellationToken cancellationToken = default)
    {
        var bytes = await exportService.ToExcelAsync(cancellationToken);
        logger.LogInformation("Export Excel du catalogue ({Size} octets).", bytes.Length);
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"articles-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    private async Task PopulateCategoriesAsync(int? selectedId, CancellationToken cancellationToken)
    {
        var categories = await Categories.GetAllAsync(cancellationToken);
        ViewData["CategoryId"] = new SelectList(categories, "CategoryId", "CategoryName", selectedId);
    }

    // ------------------------------------------------ Galerie multi-images

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImages(int id, List<IFormFile> files, CancellationToken cancellationToken)
    {
        var product = await ProductRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var existing = await context.ProductImages.Where(i => i.ProductId == id).ToListAsync(cancellationToken);
        var nextPosition = existing.Count == 0 ? 0 : existing.Max(i => i.Position) + 1;
        var added = 0;

        foreach (var file in files ?? new List<IFormFile>())
        {
            var result = await imageStorage.SaveAsync(file, cancellationToken);
            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Error;
                continue;
            }

            context.ProductImages.Add(new ProductImage
            {
                ProductId = id,
                FileName = result.FileName!,
                Position = nextPosition++,
                AltText = product.Name
            });
            added++;
        }

        if (added > 0)
        {
            product.UpdatedAt = DateTime.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
            TempData["SuccessMessage"] = $"{added} vue(s) ajoutée(s) à la galerie.";
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int imageId, CancellationToken cancellationToken)
    {
        var image = await context.ProductImages.FirstOrDefaultAsync(i => i.ProductImageId == imageId, cancellationToken);
        if (image is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var productId = image.ProductId;
        context.ProductImages.Remove(image);
        var siblings = await context.ProductImages
            .Where(i => i.ProductId == productId && i.ProductImageId != imageId)
            .OrderBy(i => i.Position)
            .ToListAsync(cancellationToken);
        for (var i = 0; i < siblings.Count; i++)
        {
            siblings[i].Position = i;
        }

        await context.SaveChangesAsync(cancellationToken);
        imageStorage.Delete(image.FileName);
        TempData["SuccessMessage"] = "Vue supprimée de la galerie.";
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveImage(int imageId, string direction, CancellationToken cancellationToken)
    {
        var image = await context.ProductImages.FirstOrDefaultAsync(i => i.ProductImageId == imageId, cancellationToken);
        if (image is null)
        {
            return NotFound();
        }

        var siblings = await context.ProductImages
            .Where(i => i.ProductId == image.ProductId)
            .OrderBy(i => i.Position)
            .ToListAsync(cancellationToken);

        var index = siblings.FindIndex(i => i.ProductImageId == imageId);
        var swap = string.Equals(direction, "up", StringComparison.OrdinalIgnoreCase) ? index - 1 : index + 1;

        if (index >= 0 && swap >= 0 && swap < siblings.Count)
        {
            (siblings[index], siblings[swap]) = (siblings[swap], siblings[index]);
            for (var i = 0; i < siblings.Count; i++)
            {
                siblings[i].Position = i;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        return RedirectToAction(nameof(Edit), new { id = image.ProductId });
    }
}
