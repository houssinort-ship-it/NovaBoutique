using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

public sealed record OrderCancelResult(bool Success, string? Error)
{
    public static OrderCancelResult Ok() => new(true, null);

    public static OrderCancelResult Fail(string error) => new(false, error);
}

/// <summary>Lecture et annulation des commandes d'un client.</summary>
public interface IOrderService
{
    /// <summary>Commande de l'utilisateur (avec ses lignes), ou null s'il n'en est pas le propriétaire.</summary>
    Task<Order?> GetForUserAsync(int orderId, string userId, CancellationToken cancellationToken);

    /// <summary>Annule une commande « En attente » et remet les articles en stock.</summary>
    Task<OrderCancelResult> CancelAsync(int orderId, string userId, CancellationToken cancellationToken);
}

public sealed class OrderService : IOrderService
{
    private readonly AppDbContext context;

    public OrderService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<Order?> GetForUserAsync(int orderId, string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return null;
        }

        return await context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
    }

    public async Task<OrderCancelResult> CancelAsync(int orderId, string userId, CancellationToken cancellationToken)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            IDbContextTransaction? transaction = context.Database.IsRelational()
                ? await context.Database.BeginTransactionAsync(cancellationToken)
                : null;

            try
            {
                var order = await context.Orders
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);

                if (order is null)
                {
                    return OrderCancelResult.Fail("Commande introuvable.");
                }

                if (order.Status != OrderStatus.Pending)
                {
                    return OrderCancelResult.Fail("Cette commande ne peut plus être annulée : elle a déjà été traitée.");
                }

                // Remise en stock des articles.
                foreach (var item in order.Items)
                {
                    if (item.ProductId is null)
                    {
                        continue;
                    }

                    var product = await context.Products.FirstOrDefaultAsync(p => p.ProductId == item.ProductId, cancellationToken);
                    if (product is not null)
                    {
                        product.QteStock += item.Quantity;
                    }
                }

                order.Status = OrderStatus.Cancelled;
                order.StatusUpdatedAt = DateTime.UtcNow;
                await context.SaveChangesAsync(cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                return OrderCancelResult.Ok();
            }
            catch
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                throw;
            }
            finally
            {
                if (transaction is not null)
                {
                    await transaction.DisposeAsync();
                }
            }
        });
    }
}
