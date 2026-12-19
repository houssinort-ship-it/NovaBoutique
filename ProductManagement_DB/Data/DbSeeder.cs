using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;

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
        await EnsurePromoCodesAsync(context, logger);
        await EnsurePromotionsAsync(context, logger);
    }

    /// <summary>Codes promotionnels de démonstration (ajoutés un par un s'ils manquent).</summary>
    private static async Task EnsurePromoCodesAsync(AppDbContext context, ILogger logger)
    {
        var seeds = new[]
        {
            new PromoCode
            {
                Code = "NOVA10",
                Type = PromoType.Percentage,
                Value = 10f,
                MinOrderAmount = 100f,
                IsActive = true,
                StartsAt = DateTime.UtcNow.AddDays(-30),
                EndsAt = DateTime.UtcNow.AddYears(1)
            },
            new PromoCode
            {
                Code = "BIENVENUE",
                Type = PromoType.FixedAmount,
                Value = 20f,
                MinOrderAmount = 150f,
                IsActive = true,
                StartsAt = DateTime.UtcNow.AddDays(-30),
                EndsAt = DateTime.UtcNow.AddYears(1)
            },
            new PromoCode
            {
                Code = "FIDELITE",
                Type = PromoType.Percentage,
                Value = 15f,
                MinOrderAmount = 200f,
                UsageLimit = 100,
                PerUserLimit = 1,
                IsActive = true,
                StartsAt = DateTime.UtcNow.AddDays(-30),
                EndsAt = DateTime.UtcNow.AddYears(1)
            }
        };

        var existing = await context.PromoCodes.Select(p => p.Code).ToListAsync();
        var missing = seeds.Where(seed => !existing.Contains(seed.Code, StringComparer.OrdinalIgnoreCase)).ToList();

        if (missing.Count == 0)
        {
            return;
        }

        context.PromoCodes.AddRange(missing);
        await context.SaveChangesAsync();
        logger.LogInformation("Codes promo ajoutés : {Codes}.", string.Join(", ", missing.Select(m => m.Code)));
    }

    /// <summary>Prix promotionnels de démonstration sur quelques articles (une seule fois).</summary>
    private static async Task EnsurePromotionsAsync(AppDbContext context, ILogger logger)
    {
        var slugs = new[] { "lampadaire-archet-noir", "table-a-manger-orme", "tapis-laine-dune" };
        var products = await context.Products
            .Where(p => p.Slug != null && slugs.Contains(p.Slug) && p.PromoPrice == null)
            .ToListAsync();

        if (products.Count == 0)
        {
            return;
        }

        foreach (var product in products)
        {
            product.PromoPrice = MathF.Round(product.Price * 0.8f, 0);
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Prix promotionnels appliqués à {Count} article(s).", products.Count);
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
        var code = configuration[$"Seed:Users:{key}:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            logger.LogInformation("Aucun compte de démonstration configuré pour le rôle {Role}.", role);
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is null)
        {
            existing = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await userManager.CreateAsync(existing, code);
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

    /// <summary>Famille du catalogue : une photo éditoriale par rayon.</summary>
    private sealed record SeedCategory(string Name, string Image, string Description);

    private static readonly SeedCategory[] Families =
    [
        new("Éclairage", "categorie-eclairage.jpg", "Suspensions, lampes de table et appliques qui rendent la lumière douce."),
        new("Mobilier", "categorie-mobilier.jpg", "Assises, tables et rangements en bois massif, dessinés pour durer."),
        new("Textile", "categorie-textile.jpg", "Lins lavés, laines tissées et velours de coton pour les pièces de vie."),
        new("Accessoires", "categorie-accessoires.jpg", "Céramique, laiton et osier : les détails qui changent une pièce.")
    ];

    private sealed record SeedArticle(
        string Name,
        float Price,
        int Stock,
        int Threshold,
        string Category,
        string Image,
        string Description,
        string Material,
        string Dimensions,
        string[]? Views = null);

    /// <summary>Catalogue de démonstration, entièrement en français et réaliste.</summary>
    private static readonly SeedArticle[] Catalogue =
    [
        new("Lampe de table Alba", 129.00f, 14, 5, "Éclairage", "lampe-alba.jpg",
            "Une base en grès émaillé et un abat-jour en lin écru : la lumière reste douce, jamais éblouissante. Elle trouve sa place sur une table de chevet comme sur un bureau.",
            "Grès émaillé, lin lavé", "Ø 26 × H 38 cm"),
        new("Suspension Halo noire", 219.50f, 3, 5, "Éclairage", "suspension-halo.jpg",
            "Un anneau d'acier laqué suspendu par un câble textile. La lumière rasante souligne un plan de travail ou une table à manger.",
            "Acier laqué, câble textile", "Ø 45 × H 22 cm, câble 180 cm"),
        new("Applique murale Ligne", 89.90f, 0, 4, "Éclairage", "applique-ligne.jpg",
            "Une applique fine en métal thermolaqué, pensée pour un couloir ou une tête de lit. Elle éclaire vers le bas sans occuper d'espace.",
            "Acier thermolaqué", "L 60 × H 8 × P 12 cm"),
        new("Lampe de chevet Silex", 115.00f, 11, 4, "Éclairage", "lampe-silex.jpg",
            "Le grès tacheté donne à cette lampe une présence minérale ; l'abat-jour en lin filtre une lumière chaude pour la lecture du soir.",
            "Grès tacheté, lin", "Ø 24 × H 34 cm", ["lampe-silex-detail.jpg"]),
        new("Suspension Colonne laiton", 289.00f, 6, 3, "Éclairage", "suspension-colonne.jpg",
            "Un cylindre de laiton brossé qui diffuse vers le bas et dessine un halo chaud sur la table. Suspendue seule ou en série de trois.",
            "Laiton brossé", "Ø 12 × H 34 cm, câble 200 cm"),
        new("Lampadaire Archet noir", 349.00f, 4, 2, "Éclairage", "lampadaire-archet.jpg",
            "Un arc d'acier qui amène la lumière au-dessus du canapé sans percer le mur. Le pied lesté de marbre garde l'ensemble stable.",
            "Acier noir mat, marbre", "H 195 cm, portée 90 cm"),

        new("Chaise bistrot Copenhague", 189.00f, 22, 6, "Mobilier", "chaise-copenhague.jpg",
            "Assise et dossier en frêne courbé, piètement fin : la chaise se range sous la table d'un geste. Elle s'empile par deux.",
            "Frêne massif, vernis mat", "L 46 × P 50 × H 80 cm, assise 45 cm", ["chaise-copenhague-detail.jpg"]),
        new("Table basse Noyer", 549.00f, 2, 3, "Mobilier", "noyer-coffee-table.jpg",
            "Un plateau en noyer massif posé sur deux tréteaux, sans quincaillerie visible. Les veines du bois varient d'une pièce à l'autre.",
            "Noyer massif huilé", "L 120 × P 62 × H 38 cm"),
        new("Étagère verticale Orme", 329.00f, 7, 3, "Mobilier", "orme-shelf.jpg",
            "Cinq tablettes en orme sur une structure d'acier fin. Assez étroite pour un couloir, assez haute pour les livres et les céramiques.",
            "Orme massif, acier noir", "L 62 × P 32 × H 180 cm"),
        new("Banc d'entrée Chêne", 249.00f, 8, 3, "Mobilier", "banc-chene.jpg",
            "Un banc de chêne aux lattes légèrement espacées, pour retirer ses chaussures sans s'asseoir de travers. Le bois se patine avec le temps.",
            "Chêne massif huilé", "L 100 × P 36 × H 45 cm"),
        new("Guéridon Lune frêne", 199.00f, 4, 2, "Mobilier", "gueridon-lune.jpg",
            "Un piètement central et un plateau rond en frêne : le guéridon tient dans un angle sans encombrer. Juste la place d'une lampe et d'un livre.",
            "Frêne massif", "Ø 45 × H 52 cm"),
        new("Fauteuil laine Aurore", 649.00f, 5, 2, "Mobilier", "fauteuil-laine-aurore.jpg",
            "Assise profonde, dossier incliné, laine bouclée : le fauteuil dans lequel on reste. La housse se déhousse pour le nettoyage.",
            "Laine bouclée, hêtre massif", "L 78 × P 84 × H 74 cm"),
        new("Table à manger Orme", 1290.00f, 2, 1, "Mobilier", "table-manger-orme.jpg",
            "Six couverts, un plateau d'orme de 4 cm et un piètement trapèze. La finition huilée supporte les taches du quotidien.",
            "Orme massif huilé", "L 200 × P 95 × H 75 cm"),
        new("Console chêne Falaise", 459.00f, 3, 2, "Mobilier", "console-chene-falaise.jpg",
            "Une console étroite à deux tiroirs, 32 cm de profondeur : elle tient dans une entrée sans bloquer le passage.",
            "Chêne massif, poignées laiton", "L 120 × P 32 × H 78 cm"),

        new("Plaid laine Écume", 79.00f, 31, 10, "Textile", "ecume-throw.jpg",
            "Laine cardée tissée sur métier, franges nouées à la main. Il se jette sur un canapé et y reste.",
            "Laine cardée 100 %", "140 × 200 cm"),
        new("Coussin lin Sable", 39.50f, 48, 12, "Textile", "sable-cushion.jpg",
            "Lin lavé, fermeture invisible, garnissage en fibres synthétiques. La housse se retire pour un lavage à 30 °C.",
            "Lin lavé, garnissage polyester", "50 × 50 cm"),
        new("Nappe coton Brut", 59.00f, 5, 8, "Textile", "brut-tablecloth.jpg",
            "Coton épais tissé serré, tombé franc. Elle se lave très bien et ne rétrécit pas au premier lavage.",
            "Coton 100 %", "180 × 250 cm"),
        new("Coussin velours Ardoise", 45.00f, 26, 8, "Textile", "coussin-ardoise.jpg",
            "Velours de coton dense, fermeture invisible, garnissage inclus. La teinte ardoise réchauffe un canapé clair.",
            "Velours de coton, garnissage polyester", "45 × 45 cm"),
        new("Tapis laine Dune", 379.00f, 3, 2, "Textile", "tapis-dune.jpg",
            "Tissé main en laine non teintée, franges naturelles. La trame irrégulière garde la trace du métier.",
            "Laine 100 %, tissage main", "160 × 230 cm"),
        new("Plaid cachemire Brume", 189.00f, 12, 4, "Textile", "plaid-cachemire-brume.jpg",
            "Un mélange de laine et de cachemire, tissé large, franges nouées à la main. Il reste léger sur les épaules et tient chaud sans peser.",
            "90 % laine, 10 % cachemire", "130 × 190 cm"),
        new("Rideau lin Ocre", 129.00f, 9, 4, "Textile", "rideau-lin-ocre.jpg",
            "Vendu par paire, œillets inox, lin lavé qui filtre la lumière sans l'éteindre. Il se froisse joliment et se repasse à peine.",
            "Lin lavé 100 %", "140 × 260 cm, la paire"),

        new("Vase grès Minéral", 64.00f, 12, 4, "Accessoires", "mineral-vase.jpg",
            "Grès tourné, émail brut à l'extérieur, étanche à l'intérieur. Pour des branches sèches comme pour un bouquet.",
            "Grès émaillé", "Ø 16 × H 28 cm"),
        new("Miroir rond Atelier", 149.00f, 9, 3, "Accessoires", "atelier-mirror.jpg",
            "Un cercle de verre et un cadre en chêne fin. Il agrandit une pièce étroite sans attirer l'attention.",
            "Verre, chêne massif", "Ø 70 × P 3 cm"),
        new("Bougie parfumée Figuier", 29.90f, 0, 6, "Accessoires", "figuier-candle.jpg",
            "Cire végétale, mèche en coton, notes de figuier et de bois clair. Environ 45 heures de combustion.",
            "Cire de colza, verre", "Ø 8 × H 9 cm, 220 g"),
        new("Bougeoirs Duo laiton", 69.00f, 18, 6, "Accessoires", "bougeoir-duo.jpg",
            "Deux hauteurs de bougeoirs en laiton massif, socle lesté. Le laiton se patine et garde la trace du temps.",
            "Laiton massif", "H 16 et 24 cm"),
        new("Panier osier Tressé", 54.00f, 15, 5, "Accessoires", "panier-osier.jpg",
            "Osier tressé main, deux anses, fond plat. Il range plaids et jouets sans les cacher.",
            "Osier naturel tressé", "Ø 38 × H 32 cm"),
        new("Plateau marbre Craie", 89.00f, 10, 4, "Accessoires", "plateau-marbre-craie.jpg",
            "Un plateau de marbre mat aux bords adoucis, pour servir ou pour ranger. Chaque plaque a ses propres veinages.",
            "Marbre mat", "L 38 × P 24 × H 2 cm"),
        new("Vase verre Givré", 74.00f, 14, 5, "Accessoires", "vase-verre-givre.jpg",
            "Verre soufflé à la bouche, surface givrée qui diffuse la lumière. Assez lourd pour ne pas basculer.",
            "Verre soufflé givré", "Ø 14 × H 24 cm")
    ];

    /// <summary>
    /// Catalogue de démonstration : les familles et les articles absents sont créés au démarrage,
    /// les données manquantes d'un article existant sont complétées, jamais écrasées.
    /// </summary>
    private static async Task EnsureCatalogAsync(AppDbContext context, IConfiguration configuration, ILogger logger)
    {
        if (!configuration.GetValue("Seed:DemoCatalog", true))
        {
            return;
        }

        var families = await EnsureCategoriesAsync(context);
        var existing = await context.Products.ToListAsync();
        var byName = existing.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var usedSlugs = new HashSet<string>(
            existing.Select(p => p.Slug).Where(s => !string.IsNullOrWhiteSpace(s))!,
            StringComparer.OrdinalIgnoreCase);

        var created = 0;
        var completed = 0;

        foreach (var article in Catalogue)
        {
            if (!byName.TryGetValue(article.Name, out var product))
            {
                product = new Product
                {
                    Name = article.Name,
                    Price = article.Price,
                    QteStock = article.Stock,
                    StockAlertThreshold = article.Threshold,
                    CategoryId = families[article.Category].CategoryId,
                    Image = article.Image,
                    Description = article.Description,
                    Material = article.Material,
                    Dimensions = article.Dimensions,
                    CreatedAt = DateTime.UtcNow
                };

                context.Products.Add(product);
                byName[article.Name] = product;
                created++;
            }
            else
            {
                var touched = false;

                if (string.IsNullOrWhiteSpace(product.Description))
                {
                    product.Description = article.Description;
                    product.Material ??= article.Material;
                    product.Dimensions ??= article.Dimensions;
                    touched = true;
                }

                if (string.IsNullOrWhiteSpace(product.Image))
                {
                    product.Image = article.Image;
                    touched = true;
                }

                if (touched)
                {
                    completed++;
                }
            }

            if (string.IsNullOrWhiteSpace(product.Slug))
            {
                product.Slug = BuildUniqueSlug(article.Name, usedSlugs);
            }
        }

        await context.SaveChangesAsync();

        var views = await EnsureProductImagesAsync(context, byName);
        logger.LogInformation(
            "Catalogue de démonstration : {Created} article(s) ajouté(s), {Completed} complété(s), {Views} vue(s) de galerie.",
            created, completed, views);
    }

    /// <summary>Crée les familles manquantes (photo + description) et renvoie l'index nom → catégorie.</summary>
    private static async Task<Dictionary<string, Category>> EnsureCategoriesAsync(AppDbContext context)
    {
        var existantes = await context.Categories.ToListAsync();
        var index = existantes.ToDictionary(c => c.CategoryName, StringComparer.OrdinalIgnoreCase);
        var changed = false;

        foreach (var famille in Families)
        {
            if (!index.TryGetValue(famille.Name, out var categorie))
            {
                categorie = new Category { CategoryName = famille.Name };
                context.Categories.Add(categorie);
                index[famille.Name] = categorie;
            }

            if (string.IsNullOrWhiteSpace(categorie.Image))
            {
                categorie.Image = famille.Image;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(categorie.Description))
            {
                categorie.Description = famille.Description;
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }

        return index;
    }

    /// <summary>Ajoute les vues de galerie déclarées par le catalogue, sans doublon.</summary>
    private static async Task<int> EnsureProductImagesAsync(AppDbContext context, Dictionary<string, Product> byName)
    {
        var added = 0;

        foreach (var article in Catalogue.Where(a => a.Views is { Length: > 0 }))
        {
            if (!byName.TryGetValue(article.Name, out var product) || product.ProductId == 0)
            {
                continue;
            }

            var existing = await context.ProductImages
                .Where(i => i.ProductId == product.ProductId)
                .Select(i => i.FileName)
                .ToListAsync();

            var position = existing.Count;
            foreach (var file in article.Views!)
            {
                if (existing.Contains(file, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                context.ProductImages.Add(new ProductImage
                {
                    ProductId = product.ProductId,
                    FileName = file,
                    AltText = $"{product.Name}, autre vue",
                    Position = position++
                });

                added++;
            }
        }

        if (added > 0)
        {
            await context.SaveChangesAsync();
        }

        return added;
    }

    /// <summary>Adresse lisible unique : « Table basse Noyer » → « table-basse-noyer ».</summary>
    private static string BuildUniqueSlug(string name, HashSet<string> used)
    {
        var baseSlug = SlugHelper.ToSlug(name);
        if (string.IsNullOrEmpty(baseSlug))
        {
            baseSlug = "article";
        }

        var candidate = baseSlug;
        var suffix = 2;
        while (!used.Add(candidate))
        {
            candidate = $"{baseSlug}-{suffix++}";
        }

        return candidate;
    }
}
