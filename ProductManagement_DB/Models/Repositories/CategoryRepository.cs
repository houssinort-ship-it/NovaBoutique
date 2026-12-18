using Microsoft.EntityFrameworkCore;

namespace ProductManagement_DB.Models.Repositories;

/// <summary>Implémentation EF Core d'accès aux catégories.</summary>
public class CategoryRepository : ICategorieRepository
{
    private readonly AppDbContext context;

    public CategoryRepository(AppDbContext context)
    {
        this.context = context;
    }

    public IList<Category> GetAll()
    {
        return context.Categories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .ToList();
    }

    public Category? GetById(int id)
    {
        return context.Categories.AsNoTracking().FirstOrDefault(c => c.CategoryId == id);
    }

    public void Add(Category c)
    {
        context.Categories.Add(c);
        context.SaveChanges();
    }

    public Category? Update(Category c)
    {
        var tracked = context.Categories.Find(c.CategoryId);
        if (tracked is null)
        {
            return null;
        }

        tracked.CategoryName = c.CategoryName;
        context.SaveChanges();
        return tracked;
    }

    public void Delete(int CategoryId)
    {
        var tracked = context.Categories.Find(CategoryId);
        if (tracked is not null)
        {
            context.Categories.Remove(tracked);
            context.SaveChanges();
        }
    }

    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoryId == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.CategoryName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        context.Categories.Add(category);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Category?> UpdateAsync(Category category, CancellationToken cancellationToken = default)
    {
        var tracked = await context.Categories.FindAsync([category.CategoryId], cancellationToken);
        if (tracked is null)
        {
            return null;
        }

        tracked.CategoryName = category.CategoryName;
        await context.SaveChangesAsync(cancellationToken);
        return tracked;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var tracked = await context.Categories.FindAsync([id], cancellationToken);
        if (tracked is null)
        {
            return false;
        }

        context.Categories.Remove(tracked);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Categories.AnyAsync(c => c.CategoryId == id, cancellationToken);
    }

    public Task<int> CountProductsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return context.Products.CountAsync(p => p.CategoryId == categoryId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetProductCountsAsync(CancellationToken cancellationToken = default)
    {
        return await context.Products
            .AsNoTracking()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);
    }

    public Task<bool> NameExistsAsync(string name, int? excludedId = null, CancellationToken cancellationToken = default)
    {
        var normalized = (name ?? string.Empty).Trim();
        return context.Categories.AnyAsync(
            c => c.CategoryName == normalized && (excludedId == null || c.CategoryId != excludedId),
            cancellationToken);
    }
}
