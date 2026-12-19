using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

public interface IAdminDashboardService
{
    /// <summary>Agrégats du tableau de bord ; <paramref name="showRevenue"/> masque le chiffre d'affaires (rôle Manager).</summary>
    Task<AdminDashboardViewModel> GetAsync(bool showRevenue, CancellationToken cancellationToken);
}

public sealed class AdminDashboardService : IAdminDashboardService
{
    private readonly AppDbContext context;

    public AdminDashboardService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<AdminDashboardViewModel> GetAsync(bool showRevenue, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var last7 = today.AddDays(-6);
        var last30 = today.AddDays(-29);

        var validOrders = context.Orders.AsNoTracking().Where(o => o.Status != OrderStatus.Cancelled);

        var revenueToday = await validOrders.Where(o => o.OrderDate >= today).SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;
        var revenue7 = await validOrders.Where(o => o.OrderDate >= last7).SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;
        var revenue30 = await validOrders.Where(o => o.OrderDate >= last30).SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;
        var revenueTotal = await validOrders.SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m;

        var orderCount = await context.Orders.AsNoTracking().CountAsync(cancellationToken);
        var orderCountToday = await context.Orders.AsNoTracking().CountAsync(o => o.OrderDate >= today, cancellationToken);

        var statusRaw = await context.Orders
            .AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byStatus = statusRaw.ToDictionary(s => s.Status.Label(), s => s.Count);

        // Meilleures ventes (quantités et chiffre d'affaires) hors commandes annulées.
        var soldItems = await context.OrderItems
            .Where(i => i.Order!.Status != OrderStatus.Cancelled)
            .Select(i => new { i.ProductName, i.Quantity, i.Price })
            .ToListAsync(cancellationToken);

        var bestSellers = soldItems
            .GroupBy(i => i.ProductName)
            .Select(g => new BestSellerItem(g.Key, g.Sum(x => x.Quantity), (decimal)g.Sum(x => x.Price * x.Quantity)))
            .OrderByDescending(b => b.Quantity)
            .Take(5)
            .ToList();

        // Ventes par jour (14 derniers jours).
        var since = today.AddDays(-13);
        var dailyRaw = await context.Orders
            .AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled && o.OrderDate >= since)
            .Select(o => new { o.OrderDate, o.TotalAmount })
            .ToListAsync(cancellationToken);

        var perDay = new List<ChartPoint>();
        for (var day = since; day <= today; day = day.AddDays(1))
        {
            var amount = dailyRaw
                .Where(o => o.OrderDate.Date == day)
                .Sum(o => (decimal)o.TotalAmount);
            perDay.Add(new ChartPoint(day.ToString("dd/MM"), amount));
        }

        // Ventes par catégorie (chiffre d'affaires).
        var catRaw = await context.OrderItems
            .Where(i => i.Order!.Status != OrderStatus.Cancelled && i.ProductId != null)
            .Join(context.Products.Include(p => p.Category),
                i => i.ProductId, p => p.ProductId,
                (i, p) => new { CategoryName = p.Category!.CategoryName, i.Quantity, i.Price })
            .ToListAsync(cancellationToken);

        var perCategory = catRaw
            .GroupBy(c => c.CategoryName)
            .Select(g => new ChartPoint(g.Key, (decimal)g.Sum(x => x.Price * x.Quantity)))
            .OrderByDescending(c => c.Value)
            .ToList();

        var productQuery = context.Products.AsNoTracking();
        var productCount = await productQuery.CountAsync(cancellationToken);
        var stockQuantity = await productQuery.SumAsync(p => (int?)p.QteStock, cancellationToken) ?? 0;
        var outOfStock = await productQuery.CountAsync(p => p.QteStock <= 0, cancellationToken);
        var lowStock = await productQuery.CountAsync(p => p.QteStock > 0 && p.QteStock <= p.StockAlertThreshold, cancellationToken);

        var priced = await productQuery.Select(p => new { p.Price, p.QteStock }).ToListAsync(cancellationToken);
        var stockValue = priced.Sum(p => (decimal)p.Price * p.QteStock);

        var lowStockProducts = await productQuery
            .Include(p => p.Category)
            .Where(p => p.QteStock <= p.StockAlertThreshold)
            .OrderBy(p => p.QteStock)
            .Take(6)
            .ToListAsync(cancellationToken);

        var customerCount = await context.Users.AsNoTracking().CountAsync(cancellationToken);

        return new AdminDashboardViewModel
        {
            ShowRevenue = showRevenue,
            RevenueToday = revenueToday,
            Revenue7 = revenue7,
            Revenue30 = revenue30,
            RevenueTotal = revenueTotal,
            OrderCount = orderCount,
            OrderCountToday = orderCountToday,
            CustomerCount = customerCount,
            ProductCount = productCount,
            LowStockCount = lowStock,
            OutOfStockCount = outOfStock,
            StockValue = stockValue,
            StockQuantity = stockQuantity,
            OrdersByStatus = byStatus,
            BestSellers = bestSellers,
            LowStockProducts = lowStockProducts,
            SalesPerDay = perDay,
            SalesPerCategory = perCategory
        };
    }
}
