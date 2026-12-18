using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Repositories;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

/// <summary>Recherche, filtres, tri et pagination des articles.</summary>
public interface IProductQueryService
{
    Task<ProductIndexViewModel> SearchAsync(ProductIndexViewModel request, int pageSize, CancellationToken cancellationToken = default);
}

public sealed class ProductQueryService : IProductQueryService
{
    private readonly IProductRepository products;
    private readonly ICategorieRepository categories;

    public ProductQueryService(IProductRepository products, ICategorieRepository categories)
    {
        this.products = products;
        this.categories = categories;
    }

    public async Task<ProductIndexViewModel> SearchAsync(ProductIndexViewModel request, int pageSize, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        pageSize = Math.Clamp(pageSize, 1, 48);

        IQueryable<Product> query = products.GetAllProducts();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(p =>
                p.Name.Contains(term) ||
                (p.Category != null && p.Category.CategoryName.Contains(term)));
        }

        if (request.CategoryId is > 0)
        {
            query = query.Where(p => p.CategoryId == request.CategoryId);
        }

        if (request.MinPrice is not null)
        {
            query = query.Where(p => p.Price >= request.MinPrice);
        }

        if (request.MaxPrice is not null)
        {
            query = query.Where(p => p.Price <= request.MaxPrice);
        }

        query = request.Availability switch
        {
            "available" => query.Where(p => p.QteStock > 0),
            "low" => query.Where(p => p.QteStock > 0 && p.QteStock <= p.StockAlertThreshold),
            "out" => query.Where(p => p.QteStock <= 0),
            _ => query
        };

        query = request.Sort switch
        {
            "name_desc" => query.OrderByDescending(p => p.Name),
            "price" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "stock" => query.OrderBy(p => p.QteStock),
            "recent" => query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var total = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        if (totalPages < 1)
        {
            totalPages = 1;
        }

        var currentPage = request.PageActuelle < 1 ? 1 : request.PageActuelle;
        if (currentPage > totalPages)
        {
            currentPage = totalPages;
        }

        var pageItems = await query
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        request.Products = pageItems;
        request.TotalPages = totalPages;
        request.PageActuelle = currentPage;
        request.TotalProduits = total;
        request.PageSize = pageSize;
        request.Categories = await categories.GetAllAsync(cancellationToken);
        return request;
    }
}
