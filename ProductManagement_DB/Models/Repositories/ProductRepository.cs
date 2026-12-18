using Microsoft.EntityFrameworkCore;

namespace ProductManagement_DB.Models.Repositories;

/// <summary>Implémentation EF Core d'accès aux articles.</summary>
public class ProductRepository : IProductRepository
{
    private readonly AppDbContext context;

    public ProductRepository(AppDbContext context)
    {
        this.context = context;
    }

    public IList<Product> GetAll()
    {
        return context.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .OrderBy(x => x.Name)
            .ToList();
    }

    public Product? GetById(int id)
    {
        return context.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleOrDefault(x => x.ProductId == id);
    }

    public void Add(Product p)
    {
        context.Products.Add(p);
        context.SaveChanges();
    }

    public IList<Product> FindByName(string name)
    {
        var term = (name ?? string.Empty).Trim();
        return context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => term == string.Empty
                        || p.Name.Contains(term)
                        || (p.Category != null && p.Category.CategoryName.Contains(term)))
            .OrderBy(p => p.Name)
            .ToList();
    }

    public Product? Update(Product p)
    {
        var tracked = context.Products.Find(p.ProductId);
        if (tracked is null)
        {
            return null;
        }

        tracked.Name = p.Name;
        tracked.Price = p.Price;
        tracked.QteStock = p.QteStock;
        tracked.StockAlertThreshold = p.StockAlertThreshold;
        tracked.CategoryId = p.CategoryId;
        tracked.Image = p.Image;
        tracked.UpdatedAt = DateTime.UtcNow;
        context.SaveChanges();
        return tracked;
    }

    public void Delete(int ProductId)
    {
        var tracked = context.Products.Find(ProductId);
        if (tracked is not null)
        {
            context.Products.Remove(tracked);
            context.SaveChanges();
        }
    }

    public IList<Product> GetProductsByCategID(int? CategId)
    {
        return context.Products
            .AsNoTracking()
            .Where(p => p.CategoryId == CategId)
            .Include(p => p.Category)
            .OrderBy(p => p.ProductId)
            .ToList();
    }

    public IQueryable<Product> GetAllProducts()
    {
        return context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .AsQueryable();
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.ProductId == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        context.Products.Add(product);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Product?> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        var tracked = await context.Products.FindAsync([product.ProductId], cancellationToken);
        if (tracked is null)
        {
            return null;
        }

        tracked.Name = product.Name;
        tracked.Price = product.Price;
        tracked.QteStock = product.QteStock;
        tracked.StockAlertThreshold = product.StockAlertThreshold;
        tracked.CategoryId = product.CategoryId;
        tracked.Image = product.Image;
        tracked.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return tracked;
    }

    public async Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var tracked = await context.Products.FindAsync([id], cancellationToken);
        if (tracked is null)
        {
            return false;
        }

        tracked.IsDeleted = true;
        tracked.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Products.AnyAsync(p => p.ProductId == id, cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return context.Products.CountAsync(cancellationToken);
    }
}
