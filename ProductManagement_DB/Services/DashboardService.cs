using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

/// <summary>Agrégats du tableau de bord.</summary>
public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class DashboardService : IDashboardService
{
    private readonly AppDbContext context;

    public DashboardService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<DashboardViewModel> GetAsync(CancellationToken cancellationToken = default)
    {
        var productQuery = context.Products.AsNoTracking();

        var productCount = await productQuery.CountAsync(cancellationToken);
        var categoryCount = await context.Categories.AsNoTracking().CountAsync(cancellationToken);
        var totalQuantity = await productQuery.SumAsync(p => (int?)p.QteStock, cancellationToken) ?? 0;
        var outOfStock = await productQuery.CountAsync(p => p.QteStock <= 0, cancellationToken);
        var lowStock = await productQuery.CountAsync(p => p.QteStock > 0 && p.QteStock <= p.StockAlertThreshold, cancellationToken);

        var priced = await productQuery
            .Select(p => new { p.Price, p.QteStock })
            .ToListAsync(cancellationToken);
        var totalValue = priced.Sum(p => (decimal)p.Price * p.QteStock);

        var lowStockProducts = await productQuery
            .Include(p => p.Category)
            .Where(p => p.QteStock <= p.StockAlertThreshold)
            .OrderBy(p => p.QteStock)
            .ThenBy(p => p.Name)
            .Take(6)
            .ToListAsync(cancellationToken);

        var recentProducts = await productQuery
            .Include(p => p.Category)
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .ToListAsync(cancellationToken);

        var featured = await productQuery
            .Include(p => p.Category)
            .OrderByDescending(p => p.Image != null && p.Image != "")
            .ThenByDescending(p => p.CreatedAt)
            .Take(4)
            .ToListAsync(cancellationToken);

        var breakdownRaw = await context.Categories
            .AsNoTracking()
            .Select(c => new
            {
                c.CategoryId,
                c.CategoryName,
                c.Image,
                ProductCount = c.Products!.Count(),
                StockQuantity = c.Products.Sum(p => (int?)p.QteStock) ?? 0,
                StockValue = c.Products.Sum(p => (float?)(p.Price * p.QteStock)) ?? 0f
            })
            .OrderByDescending(c => c.ProductCount)
            .ToListAsync(cancellationToken);

        var maxCount = breakdownRaw.Count == 0 ? 1 : Math.Max(1, breakdownRaw.Max(c => c.ProductCount));
        var breakdown = breakdownRaw
            .Select(c => new CategoryBreakdownItem
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                Image = c.Image,
                ProductCount = c.ProductCount,
                StockQuantity = c.StockQuantity,
                StockValue = (decimal)c.StockValue,
                Share = Math.Round(c.ProductCount * 100d / maxCount, 1)
            })
            .ToList();

        var orderCount = await context.Orders.AsNoTracking().CountAsync(cancellationToken);
        var revenue = await context.Orders.AsNoTracking().SumAsync(o => (float?)o.TotalAmount, cancellationToken) ?? 0f;

        var recentOrders = await context.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.OrderDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        return new DashboardViewModel
        {
            ProductCount = productCount,
            CategoryCount = categoryCount,
            TotalStockValue = totalValue,
            TotalStockQuantity = totalQuantity,
            OutOfStockCount = outOfStock,
            LowStockCount = lowStock,
            OrderCount = orderCount,
            OrdersRevenue = (decimal)revenue,
            Breakdown = breakdown,
            LowStockProducts = lowStockProducts,
            RecentProducts = recentProducts,
            FeaturedProducts = featured,
            RecentOrders = recentOrders
        };
    }
}
