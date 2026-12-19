using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Controllers;

/// <summary>Fichiers SEO : sitemap.xml et robots.txt.</summary>
public class SeoController : Controller
{
    private readonly AppDbContext context;

    public SeoController(AppDbContext context)
    {
        this.context = context;
    }

    [HttpGet("/sitemap.xml")]
    [OutputCache(Duration = 3600)]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";

        var products = await context.Products
            .AsNoTracking()
            .Where(p => p.Slug != null && p.Slug != "")
            .Select(p => new { p.Slug, p.UpdatedAt, p.CreatedAt })
            .ToListAsync(cancellationToken);

        var xml = new StringBuilder();
        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        xml.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");

        void AddUrl(string path, DateTime? lastmod, string frequency = "weekly", string priority = "0.6")
        {
            xml.Append("  <url>\n");
            xml.Append($"    <loc>{baseUrl}{path}</loc>\n");
            if (lastmod.HasValue)
            {
                xml.Append($"    <lastmod>{lastmod.Value:yyyy-MM-dd}</lastmod>\n");
            }
            xml.Append($"    <changefreq>{frequency}</changefreq>\n");
            xml.Append($"    <priority>{priority}</priority>\n");
            xml.Append("  </url>\n");
        }

        AddUrl("/", null, "daily", "1.0");
        AddUrl("/boutique", null, "daily", "0.9");
        AddUrl("/a-propos", null, "monthly", "0.4");
        AddUrl("/contact", null, "monthly", "0.4");
        AddUrl("/livraison-retours", null, "monthly", "0.4");
        AddUrl("/faq", null, "monthly", "0.4");
        AddUrl("/cgv", null, "yearly", "0.3");
        AddUrl("/mentions-legales", null, "yearly", "0.3");

        foreach (var product in products)
        {
            AddUrl($"/boutique/{product.Slug}", product.UpdatedAt ?? product.CreatedAt, "weekly", "0.7");
        }

        xml.Append("</urlset>\n");
        return Content(xml.ToString(), "application/xml", Encoding.UTF8);
    }

    [HttpGet("/robots.txt")]
    [OutputCache(Duration = 3600)]
    public IActionResult Robots()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var content = string.Join("\n", new[]
        {
            "User-agent: *",
            "Allow: /",
            "Disallow: /backoffice",
            "Disallow: /Admin",
            "Disallow: /Account",
            "Disallow: /Panier",
            "",
            $"Sitemap: {baseUrl}/sitemap.xml",
            ""
        });

        return Content(content, "text/plain");
    }
}
