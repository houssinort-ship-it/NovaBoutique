using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ProductManagement_DB.Models;
using ProductManagement_DB.Models.Help;

namespace ProductManagement_DB.Services;

/// <summary>Données du formulaire de commande transmises par le contrôleur.</summary>
public sealed record CheckoutRequest(
    string CustomerName,
    string Phone,
    string Email,
    string Address,
    string City,
    string Governorate,
    string? Notes,
    string? PaymentMethod,
    string? UserId,
    float Shipping,
    float Discount,
    string? PromoCode);

public sealed record OrderPlacementResult(bool Success, string? Error, Order? Order)
{
    public static OrderPlacementResult Ok(Order order) => new(true, null, order);

    public static OrderPlacementResult Fail(string error) => new(false, error, null);
}

/// <summary>
/// Validation et enregistrement d'une commande : contrôle du stock, décrément et création
/// de la commande dans une transaction (rejet si le stock est devenu insuffisant).
/// </summary>
public interface ICheckoutService
{
    Task<OrderPlacementResult> PlaceOrderAsync(
        CheckoutRequest request,
        IReadOnlyCollection<Item> cartLines,
        CancellationToken cancellationToken = default(CancellationToken));

}

public sealed class CheckoutService : ICheckoutService
{
    private readonly AppDbContext context;
    private readonly IEmailSender emailSender;
    private readonly ILogger<CheckoutService> logger;

    public CheckoutService(AppDbContext context, IEmailSender emailSender, ILogger<CheckoutService> logger)
    {
        this.context = context;
        this.emailSender = emailSender;
        this.logger = logger;
    }

    public async Task<OrderPlacementResult> PlaceOrderAsync(
        CheckoutRequest request,
        IReadOnlyCollection<Item> cartLines,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        if (cartLines is null || cartLines.Count == 0)
        {
            return OrderPlacementResult.Fail("Votre panier est vide.");
        }

        // 1. Vérification complète du stock avant toute modification.
        var productIds = cartLines.Select(l => l.ProductId).Distinct().ToList();
        var products = await context.Products
            .Where(p => productIds.Contains(p.ProductId))
            .ToDictionaryAsync(p => p.ProductId, cancellationToken);

        foreach (var line in cartLines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                return OrderPlacementResult.Fail($"L'article « {line.Description} » n'est plus disponible.");
            }

            if (product.QteStock < line.quantite)
            {
                return OrderPlacementResult.Fail(
                    $"Stock insuffisant pour « {product.Name} » : {product.QteStock} unité(s) restante(s).");
            }
        }

        // 2. Décrément du stock et création de la commande, dans une transaction.
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            IDbContextTransaction? transaction = context.Database.IsRelational()
                ? await context.Database.BeginTransactionAsync(cancellationToken)
                : null;

            try
            {
                var order = new Order
                {
                    OrderNumber = await GenerateOrderNumberAsync(cancellationToken),
                    CustomerName = request.CustomerName.Trim(),
                    Phone = request.Phone.Trim(),
                    Email = request.Email.Trim(),
                    Address = request.Address.Trim(),
                    City = request.City.Trim(),
                    Governorate = request.Governorate.Trim(),
                    Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                    PaymentMethod = request.PaymentMethod,
                    UserId = request.UserId,
                    Status = OrderStatus.Pending,
                    StatusUpdatedAt = DateTime.UtcNow,
                    OrderDate = DateTime.UtcNow,
                    PromoCode = request.PromoCode,
                    Items = new List<OrderItem>()
                };

                foreach (var line in cartLines)
                {
                    var product = products[line.ProductId];
                    product.QteStock -= line.quantite;

                    order.Items.Add(new OrderItem
                    {
                        ProductId = product.ProductId,
                        ProductName = product.Name,
                        Quantity = line.quantite,
                        Price = product.EffectivePrice
                    });
                }

                order.Subtotal = order.Items.Sum(i => i.Price * i.Quantity);
                order.ShippingFee = request.Shipping;
                order.DiscountAmount = Math.Min(request.Discount, order.Subtotal);
                order.TotalAmount = MathF.Max(0f, order.Subtotal - order.DiscountAmount) + order.ShippingFee;

                context.Orders.Add(order);
                await context.SaveChangesAsync(cancellationToken);

                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                logger.LogInformation(
                    "Commande {OrderNumber} créée pour {Email} ({Total} TND, {Items} ligne(s)).",
                    order.OrderNumber, order.Email, order.TotalAmount, order.Items.Count);

                // 3. E-mail de confirmation, sans bloquer la commande en cas d'échec.
                try
                {
                    await emailSender.SendOrderConfirmationAsync(order, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Échec de l'envoi de l'e-mail de confirmation pour {OrderNumber}.", order.OrderNumber);
                }

                return OrderPlacementResult.Ok(order);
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

    /// <summary>Numéro lisible unique : NOVA-{année}-{séquence sur 6 chiffres}.</summary>
    private async Task<string> GenerateOrderNumberAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"NOVA-{year}-";

        var last = await context.Orders
            .Where(o => o.OrderNumber != null && o.OrderNumber.StartsWith(prefix))
            .OrderByDescending(o => o.OrderNumber)
            .Select(o => o.OrderNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var sequence = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var parsed))
        {
            sequence = parsed + 1;
        }

        return prefix + sequence.ToString("D6");
    }
}
