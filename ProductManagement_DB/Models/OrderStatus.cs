namespace ProductManagement_DB.Models;

/// <summary>Cycle de vie d'une commande.</summary>
public enum OrderStatus
{
    /// <summary>En attente — la commande vient d'être passée, annulable.</summary>
    Pending = 1,

    /// <summary>Confirmée — validée par la boutique.</summary>
    Confirmed = 2,

    /// <summary>Expédiée — remise au transporteur.</summary>
    Shipped = 3,

    /// <summary>Livrée — réceptionnée par le client.</summary>
    Delivered = 4,

    /// <summary>Annulée — par le client (tant que la commande est en attente) ou la boutique.</summary>
    Cancelled = 5
}

/// <summary>Libellés français et classes d'affichage des statuts de commande.</summary>
public static class OrderStatusInfo
{
    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "En attente",
        OrderStatus.Confirmed => "Confirmée",
        OrderStatus.Shipped => "Expédiée",
        OrderStatus.Delivered => "Livrée",
        OrderStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

    public static string CssClass(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "is-pending",
        OrderStatus.Confirmed => "is-confirmed",
        OrderStatus.Shipped => "is-shipped",
        OrderStatus.Delivered => "is-delivered",
        OrderStatus.Cancelled => "is-cancelled",
        _ => "is-pending"
    };

    /// <summary>Étapes affichées dans la frise de suivi (hors annulation).</summary>
    public static readonly OrderStatus[] Timeline =
    {
        OrderStatus.Pending,
        OrderStatus.Confirmed,
        OrderStatus.Shipped,
        OrderStatus.Delivered
    };
}
