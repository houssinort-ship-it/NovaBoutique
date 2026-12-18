using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Repositories;

namespace ProductManagement_DB.Services;

public sealed record OrderPlacementResult(bool Success, string? Error, Order? Order)
{
    public static OrderPlacementResult Ok(Order order) => new(true, null, order);

    public static OrderPlacementResult Fail(string error) => new(false, error, null);
}

/// <summary>Validation et enregistrement d'une commande, avec décrément du stock.</summary>
public interface ICheckoutService
{
    Task<OrderPlacementResult> PlaceOrderAsync(
        string customerName,
        string email,
        string? userId,
        string address,
        string? paymentMethod,
        IReadOnlyCollection<Models.Help.Item> cartLines,
        CancellationToken cancellationToken = default);
}

public sealed class CheckoutService : ICheckoutService
{
    private readonly IProductRepository products;
    private readonly IOrderRepository orders;
    private readonly ILogger<CheckoutService> logger;

    public CheckoutService(IProductRepository products, IOrderRepository orders, ILogger<CheckoutService> logger)
    {
        this.products = products;
        this.orders = orders;
        this.logger = logger;
    }

    public async Task<OrderPlacementResult> PlaceOrderAsync(
        string customerName,
        string email,
        string? userId,
        string address,
        string? paymentMethod,
        IReadOnlyCollection<Models.Help.Item> cartLines,
        CancellationToken cancellationToken = default)
    {
        if (cartLines is null || cartLines.Count == 0)
        {
            return OrderPlacementResult.Fail("Votre panier est vide.");
        }

        // 1. Vérification de la disponibilité de chaque article.
        foreach (var line in cartLines)
        {
            var product = await products.GetByIdAsync(line.ProductId, cancellationToken);
            if (product is null)
            {
                return OrderPlacementResult.Fail($"L'article « {line.Description} » n'est plus disponible.");
            }

            if (product.QteStock < line.quantite)
            {
                return OrderPlacementResult.Fail(
                    $"Stock insuffisant pour « {product.Name} » : {product.QteStock} unité(s) restante(s).");
            }
        }

        // 2. Décrément du stock et construction de la commande.
        var order = new Order
        {
            CustomerName = customerName,
            Email = email,
            UserId = userId,
            Address = address.Trim(),
            PaymentMethod = paymentMethod,
            OrderDate = DateTime.UtcNow,
            Items = new List<OrderItem>()
        };

        foreach (var line in cartLines)
        {
            var product = await products.GetByIdAsync(line.ProductId, cancellationToken);
            if (product is null)
            {
                continue;
            }

            product.QteStock -= line.quantite;
            await products.UpdateAsync(product, cancellationToken);

            order.Items.Add(new OrderItem
            {
                ProductId = product.ProductId,
                ProductName = product.Name,
                Quantity = line.quantite,
                Price = product.Price
            });
        }

        order.TotalAmount = order.Items.Sum(i => i.Price * i.Quantity);
        await orders.AddAsync(order, cancellationToken);

        logger.LogInformation("Commande {OrderId} créée pour {Email} ({Total} TND).", order.Id, email, order.TotalAmount);
        return OrderPlacementResult.Ok(order);
    }
}
