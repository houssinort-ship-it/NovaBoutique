namespace ProductManagement_DB.ViewModels;

/// <summary>Agrégat affiché par une répartition (catégorie) du tableau de bord.</summary>
public class CategoryBreakdownItem
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public int ProductCount { get; set; }

    public int StockQuantity { get; set; }

    public decimal StockValue { get; set; }

    /// <summary>Photo éditoriale de la famille, si elle en a une.</summary>
    public string? Image { get; set; }

    /// <summary>Part du nombre d'articles la plus élevée (0-100), pour dessiner les barres.</summary>
    public double Share { get; set; }
}

/// <summary>Données du tableau de bord.</summary>
public class DashboardViewModel
{
    public int ProductCount { get; set; }

    public int CategoryCount { get; set; }

    public decimal TotalStockValue { get; set; }

    public int TotalStockQuantity { get; set; }

    public int OutOfStockCount { get; set; }

    public int LowStockCount { get; set; }

    public int OrderCount { get; set; }

    public decimal OrdersRevenue { get; set; }

    public IReadOnlyList<CategoryBreakdownItem> Breakdown { get; set; } = Array.Empty<CategoryBreakdownItem>();

    public IReadOnlyList<Models.Product> LowStockProducts { get; set; } = Array.Empty<Models.Product>();

    public IReadOnlyList<Models.Product> RecentProducts { get; set; } = Array.Empty<Models.Product>();

    /// <summary>Articles mis en avant sur la page d'accueil (ceux qui ont une photo d'abord).</summary>
    public IReadOnlyList<Models.Product> FeaturedProducts { get; set; } = Array.Empty<Models.Product>();

    public IReadOnlyList<Models.Order> RecentOrders { get; set; } = Array.Empty<Models.Order>();
}
