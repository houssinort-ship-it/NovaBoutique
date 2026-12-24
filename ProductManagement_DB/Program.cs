using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Data;
using ProductManagement_DB.Infrastructure;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Help;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Hébergement (Render, Docker) : le port d'écoute vient de la variable PORT ------------
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

// --- Proxy inverse (Render) : X-Forwarded-Proto / X-Forwarded-For ------------------------
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// QuestPDF (factures PDF) — licence communautaire.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// --- Culture : prix et dates au format français ------------------------------------------
var culture = CultureInfo.GetCultureInfo("fr-FR");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// --- Base de données ---------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("ProductDBConnection")
    ?? throw new InvalidOperationException(
        "La chaîne de connexion 'ProductDBConnection' est absente de la configuration.");

builder.Services.AddDbContextPool<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

// --- ASP.NET Identity --------------------------------------------------------------
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // Politique de mot de passe de l'application.
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequiredLength = 6;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.Name = "Nova.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// --- Dépôts et services de l'application -------------------------------------------------
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategorieRepository, CategoryRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IProductQueryService, ProductQueryService>();
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IProductExportService, ProductExportService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IShopService, ShopService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IPromoService, PromoService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IWishlistService, WishlistService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IStockNotificationService, StockNotificationService>();
builder.Services.AddScoped<INewsletterService, NewsletterService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IOrderExportService, OrderExportService>();
builder.Services.AddScoped<IEmailSender, ConsoleEmailSender>();
builder.Services.AddScoped<CartHydrationFilter>();

// --- Compression des réponses et cache de sortie ------------------------------------------
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes
        .Concat(new[] { "application/json", "image/svg+xml", "application/xml" });
});
builder.Services.AddOutputCache();

// --- Panier ------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.Name = "Nova.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services
    .AddControllersWithViews(options =>
    {
        // Protection globale contre les requêtes forgées sur toutes les actions POST.
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());

        // Recharge le panier enregistré d'un utilisateur connecté (nouvel appareil, session expirée).
        options.Filters.AddService<CartHydrationFilter>();
    })
    .AddJsonOptions(options =>
    {
        // Le panier répond avec les noms de propriétés exacts attendus par Monscript.js
        // (ct, Total, Quatite, TotalRow) : on conserve donc le nommage d'origine.
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

var app = builder.Build();

ListeCart.Configure(app.Services.GetRequiredService<IHttpContextAccessor>());

// --- Pipeline HTTP -----------------------------------------------------------------------
app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");
app.UseHttpsRedirection();
app.UseSecurityHeaders();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.UseOutputCache();

app.MapStaticAssets();

// Back-office sous /backoffice pour ne pas entrer en conflit avec les contrôleurs
// d'administration historiques montés sur /Admin/...
app.MapAreaControllerRoute(
    name: "adminArea",
    areaName: "Admin",
    pattern: "backoffice/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// --- Sonde de santé (Render) -------------------------------------------------------------
app.MapGet("/health", () => Results.Text("ok"));

// --- Rôles et comptes de l'atelier -------------------------------------------------------
await DbSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);

app.Run();

/// <summary>Point d'entrée exposé aux tests d'intégration (WebApplicationFactory).</summary>
public partial class Program
{
}
