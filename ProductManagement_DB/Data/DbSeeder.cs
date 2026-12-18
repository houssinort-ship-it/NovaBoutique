using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Data;

/// <summary>
/// Données de départ : rôles (Admin, Manager, User), comptes de démonstration et
/// un catalogue d'exemple pour que l'application soit utilisable dès le premier lancement.
/// Les identifiants de démonstration proviennent de la configuration (jamais du code).
/// </summary>
public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string ManagerRole = "Manager";
    public const string UserRole = "User";

    public static readonly string[] Roles = [AdminRole, ManagerRole, UserRole];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Les migrations restent la seule source de vérité du schéma relationnel.
        // Les tests d'intégration utilisent un fournisseur en mémoire, créé à la volée.
        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        await EnsureRolesAsync(roleManager, logger);
        await EnsureUserAsync(userManager, configuration, logger, "Admin", AdminRole);
        await EnsureUserAsync(userManager, configuration, logger, "Manager", ManagerRole);
        await EnsureUserAsync(userManager, configuration, logger, "User", UserRole);
        await EnsureCatalogAsync(context, configuration, logger);
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (result.Succeeded)
            {
                logger.LogInformation("Rôle {Role} créé.", role);
            }
            else
            {
                logger.LogWarning("Création du rôle {Role} impossible : {Errors}",
                    role, string.Join(" | ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<IdentityUser> userManager,
        IConfiguration configuration,
        ILogger logger,
        string key,
        string role)
    {
        var email = configuration[$"Seed:Users:{key}:Email"];
        var password = configuration[$"Seed:Users:{key}:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Aucun compte de démonstration configuré pour le rôle {Role}.", role);
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is null)
        {
            existing = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await userManager.CreateAsync(existing, password);
            if (!created.Succeeded)
            {
                logger.LogWarning("Création du compte {Email} impossible : {Errors}",
                    email, string.Join(" | ", created.Errors.Select(e => e.Description)));
                return;
            }

            logger.LogInformation("Compte de démonstration {Email} créé.", email);
        }

        if (!await userManager.IsInRoleAsync(existing, role))
        {
            await userManager.AddToRoleAsync(existing, role);
        }
    }

    /// <summary>Catalogue d'exemple : uniquement si la base ne contient encore aucun article.</summary>
    private static async Task EnsureCatalogAsync(AppDbContext context, IConfiguration configuration, ILogger logger)
    {
        if (!configuration.GetValue("Seed:DemoCatalog", true))
        {
            return;
        }

        if (await context.Products.AnyAsync())
        {
            return;
        }

        var categories = new[]
        {
            new Category { CategoryName = "Éclairage" },
            new Category { CategoryName = "Mobilier" },
            new Category { CategoryName = "Textile" },
            new Category { CategoryName = "Accessoires" }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        var eclairage = categories[0].CategoryId;
        var mobilier = categories[1].CategoryId;
        var textile = categories[2].CategoryId;
        var accessoires = categories[3].CategoryId;

        context.Products.AddRange(
            new Product { Name = "Lampe de table Alba", Price = 129.00f, QteStock = 14, StockAlertThreshold = 5, CategoryId = eclairage, Image = "lampe-alba.jpg" },
            new Product { Name = "Suspension Halo noire", Price = 219.50f, QteStock = 3, StockAlertThreshold = 5, CategoryId = eclairage, Image = "suspension-halo.jpg" },
            new Product { Name = "Applique murale Ligne", Price = 89.90f, QteStock = 0, StockAlertThreshold = 4, CategoryId = eclairage, Image = "applique-ligne.jpg" },
            new Product { Name = "Chaise bistrot Copenhague", Price = 189.00f, QteStock = 22, StockAlertThreshold = 6, CategoryId = mobilier, Image = "chaise-copenhague.jpg" },
            new Product { Name = "Table basse Noyer", Price = 549.00f, QteStock = 2, StockAlertThreshold = 3, CategoryId = mobilier, Image = "noyer-coffee-table.jpg" },
            new Product { Name = "Étagère verticale Orme", Price = 329.00f, QteStock = 7, StockAlertThreshold = 3, CategoryId = mobilier, Image = "orme-shelf.jpg" },
            new Product { Name = "Plaid laine Écume", Price = 79.00f, QteStock = 31, StockAlertThreshold = 10, CategoryId = textile, Image = "ecume-throw.jpg" },
            new Product { Name = "Coussin lin Sable", Price = 39.50f, QteStock = 48, StockAlertThreshold = 12, CategoryId = textile, Image = "sable-cushion.jpg" },
            new Product { Name = "Nappe coton Brut", Price = 59.00f, QteStock = 5, StockAlertThreshold = 8, CategoryId = textile, Image = "brut-tablecloth.jpg" },
            new Product { Name = "Vase grès Minéral", Price = 64.00f, QteStock = 12, StockAlertThreshold = 4, CategoryId = accessoires, Image = "mineral-vase.jpg" },
            new Product { Name = "Miroir rond Atelier", Price = 149.00f, QteStock = 9, StockAlertThreshold = 3, CategoryId = accessoires, Image = "atelier-mirror.jpg" },
            new Product { Name = "Bougie parfumée Figuier", Price = 29.90f, QteStock = 0, StockAlertThreshold = 6, CategoryId = accessoires, Image = "figuier-candle.jpg" });

        await context.SaveChangesAsync();
        logger.LogInformation("Catalogue de démonstration créé (4 catégories, 12 articles).");
    }
}
