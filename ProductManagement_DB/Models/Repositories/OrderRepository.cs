using Microsoft.EntityFrameworkCore;

namespace ProductManagement_DB.Models.Repositories;

/// <summary>Implémentation EF Core d'accès aux commandes.</summary>
public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext context;

    public OrderRepository(AppDbContext context)
    {
        this.context = context;
    }

    public void Add(Order o)
    {
        context.Orders.Add(o);
        context.SaveChanges();
    }

    public Order? GetById(int id)
    {
        return context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefault(o => o.Id == id);
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        context.Orders.Add(order);
        return context.SaveChangesAsync(cancellationToken);
    }

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetAllWithItemsAsync(CancellationToken cancellationToken = default)
    {
        return await context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);
    }
}
