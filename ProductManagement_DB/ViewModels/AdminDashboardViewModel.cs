namespace ProductManagement_DB.ViewModels;

public sealed record BestSellerItem(string Name, int Quantity, decimal Revenue);

public sealed record ChartPoint(string Label, decimal Value);

/// <summary>Données du tableau de bord du back-office.</summary>
public sealed class AdminDashboardViewModel
{
    public bool ShowRevenue { get; init; } = true;

    public decimal RevenueToday { get; init; }
    public decimal Revenue7 { get; init; }
    public decimal Revenue30 { get; init; }
    public decimal RevenueTotal { get; init; }

    public int OrderCount { get; init; }
    public int OrderCountToday { get; init; }
    public int CustomerCount { get; init; }
    public int ProductCount { get; init; }
    public int LowStockCount { get; init; }
    public int OutOfStockCount { get; init; }

    public decimal StockValue { get; init; }
    public int StockQuantity { get; init; }

    public IReadOnlyDictionary<string, int> OrdersByStatus { get; init; } = new Dictionary<string, int>();

    public IReadOnlyList<BestSellerItem> BestSellers { get; init; } = Array.Empty<BestSellerItem>();

    public IReadOnlyList<Models.Product> LowStockProducts { get; init; } = Array.Empty<Models.Product>();

    public IReadOnlyList<ChartPoint> SalesPerDay { get; init; } = Array.Empty<ChartPoint>();

    public IReadOnlyList<ChartPoint> SalesPerCategory { get; init; } = Array.Empty<ChartPoint>();
}
