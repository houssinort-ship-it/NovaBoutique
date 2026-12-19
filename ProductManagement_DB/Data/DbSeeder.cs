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

    /// <summary>
    /// Catalogue d'exemple : les catégories et les articles absents sont ajoutés au
    /// démarrage, sans jamais dupliquer ni écraser une ligne déjà en base.
    /// </summary>
    private static async Task EnsureCatalogAsync(AppDbContext context, IConfiguration configuration, ILogger logger)
    {
        if (!configuration.GetValue("Seed:DemoCatalog", true))
        {
            return;
        }

        var categories = await EnsureCategoriesAsync(context);

        var articles = new (string Name, float Price, int Stock, int Threshold, string Category, string Image)[]
        {
            ("Lampe de table Alba", 129.00f, 14, 5, "Éclairage", "lampe-alba.jpg"),
            ("Suspension Halo noire", 219.50f, 3, 5, "Éclairage", "suspension-halo.jpg"),
            ("Applique murale Ligne", 89.90f, 0, 4, "Éclairage", "applique-ligne.jpg"),
            ("Lampe de chevet Silex", 115.00f, 11, 4, "Éclairage", "lampe-silex.jpg"),
            ("Suspension Colonne laiton", 289.00f, 6, 3, "Éclairage", "suspension-colonne.jpg"),
            ("Chaise bistrot Copenhague", 189.00f, 22, 6, "Mobilier", "chaise-copenhague.jpg"),
            ("Table basse Noyer", 549.00f, 2, 3, "Mobilier", "noyer-coffee-table.jpg"),
            ("Étagère verticale Orme", 329.00f, 7, 3, "Mobilier", "orme-shelf.jpg"),
            ("Banc d'entrée Chêne", 249.00f, 8, 3, "Mobilier", "banc-chene.jpg"),
            ("Guéridon Lune frêne", 199.00f, 4, 2, "Mobilier", "gueridon-lune.jpg"),
            ("Plaid laine Écume", 79.00f, 31, 10, "Textile", "ecume-throw.jpg"),
            ("Coussin lin Sable", 39.50f, 48, 12, "Textile", "sable-cushion.jpg"),
            ("Nappe coton Brut", 59.00f, 5, 8, "Textile", "brut-tablecloth.jpg"),
            ("Coussin velours Ardoise", 45.00f, 26, 8, "Textile", "coussin-ardoise.jpg"),
            ("Tapis laine Dune", 379.00f, 3, 2, "Textile", "tapis-dune.jpg"),
            ("Vase grès Minéral", 64.00f, 12, 4, "Accessoires", "mineral-vase.jpg"),
            ("Miroir rond Atelier", 149.00f, 9, 3, "Accessoires", "atelier-mirror.jpg"),
            ("Bougie parfumée Figuier", 29.90f, 0, 6, "Accessoires", "figuier-candle.jpg"),
            ("Bougeoirs Duo laiton", 69.00f, 18, 6, "Accessoires", "bougeoir-duo.jpg"),
            ("Panier osier Tressé", 54.00f, 15, 5, "Accessoires", "panier-osier.jpg")
        };

        var connus = await context.Products.Select(p => p.Name).ToListAsync();
        var presents = new HashSet<string>(connus, StringComparer.OrdinalIgnoreCase);

        var manquants = articles
            .Where(a => !presents.Contains(a.Name))
            .Select(a => new Product
            {
                Name = a.Name,
                Price = a.Price,
                QteStock = a.Stock,
                StockAlertThreshold = a.Threshold,
                CategoryId = categories[a.Category].CategoryId,
                Image = a.Image
            })
            .ToList();

        if (manquants.Count == 0)
        {
            return;
        }

        context.Products.AddRange(manquants);
        await context.SaveChangesAsync();
        logger.LogInformation("Catalogue de démonstration complété : {Count} article(s) ajouté(s).", manquants.Count);
    }

    /// <summary>Crée les catégories manquantes et renvoie l'index nom → catégorie.</summary>
    private static async Task<Dictionary<string, Category>> EnsureCategoriesAsync(AppDbContext context)
    {
        var existantes = await context.Categories.ToListAsync();
        var index = existantes.ToDictionary(c => c.CategoryName, StringComparer.OrdinalIgnoreCase);

        foreach (var nom in new[] { "Éclairage", "Mobilier", "Textile", "Accessoires" })
        {
            if (index.ContainsKey(nom))
            {
                continue;
            }

            var categorie = new Category { CategoryName = nom };
            context.Categories.Add(categorie);
            index[nom] = categorie;
        }

        await context.SaveChangesAsync();
        return index;
    }
}
