using System.Text.Json;

namespace ProductManagement_DB.Models.Help;

/// <summary>
/// Panier de l'utilisateur.
///
/// <c>Instance</c> résout le panier <b>de la session HTTP courante</b> et le persiste dans
/// <see cref="Microsoft.AspNetCore.Http.ISession"/> à chaque modification, afin que deux
/// visiteurs ne partagent jamais le même panier.
/// </summary>
public class ListeCart
{
    private const string SessionKey = "nova.cart";

    private static IHttpContextAccessor? _httpContextAccessor;

    public List<Item> Items { get; private set; }

    /// <summary>Injecté au démarrage de l'application (voir <c>Program.cs</c>).</summary>
    public static void Configure(IHttpContextAccessor accessor) => _httpContextAccessor = accessor;

    /// <summary>Panier de la session courante (une seule instance par requête).</summary>
    public static ListeCart Instance
    {
        get
        {
            var httpContext = _httpContextAccessor?.HttpContext;
            if (httpContext is null)
            {
                return new ListeCart();
            }

            if (httpContext.Items[SessionKey] is ListeCart cached)
            {
                return cached;
            }

            var cart = Load(httpContext);
            httpContext.Items[SessionKey] = cart;
            return cart;
        }
    }

    public ListeCart()
    {
        Items = new List<Item>();
    }

    public void AddItem(Product prod)
    {
        var existing = Items.FirstOrDefault(a => a.ProductId == prod.ProductId);
        if (existing is not null)
        {
            existing.quantite++;
            Persist();
            return;
        }

        Items.Add(new Item(prod) { quantite = 1 });
        Persist();
    }

    public void SetLessOneItem(Product prod)
    {
        var existing = Items.FirstOrDefault(a => a.ProductId == prod.ProductId);
        if (existing is null)
        {
            return;
        }

        if (existing.quantite <= 1)
        {
            Items.Remove(existing);
        }
        else
        {
            existing.quantite--;
        }

        Persist();
    }

    public void SetItemQuantity(Product prod, int quantity)
    {
        if (quantity <= 0)
        {
            RemoveItem(prod);
            return;
        }

        var existing = Items.FirstOrDefault(a => a.ProductId == prod.ProductId);
        if (existing is null)
        {
            Items.Add(new Item(prod) { quantite = quantity });
        }
        else
        {
            existing.quantite = quantity;
        }

        Persist();
    }

    public void RemoveItem(Product prod)
    {
        var existing = Items.FirstOrDefault(a => a.ProductId == prod.ProductId);
        if (existing is not null)
        {
            Items.Remove(existing);
            Persist();
        }
    }

    /// <summary>Vide le panier (utilisé après validation d'une commande).</summary>
    public void Clear()
    {
        Items.Clear();
        Persist();
    }

    public float GetSubTotal() => Items.Sum(i => i.TotalPrice);

    public int GetTotalQuantity() => Items.Sum(i => i.quantite);

    /// <summary>Vide la liste des articles.</summary>
    public void setToNUll()
    {
        Items.Clear();
        Persist();
    }

    public void Persist()
    {
        var httpContext = _httpContextAccessor?.HttpContext;
        if (httpContext is null)
        {
            return;
        }

        try
        {
            var snapshot = Items.Select(i => new CartLine
            {
                ProductId = i.ProductId,
                Name = i.Prod?.Name ?? i.Description,
                Price = i.UnitPrice,
                CategoryId = i.categoryId,
                CategoryName = i.category?.CategoryName,
                Image = i.Prod?.Image,
                QteStock = i.Prod?.QteStock ?? 0,
                Quantity = i.quantite
            }).ToList();

            httpContext.Session.SetString(SessionKey, JsonSerializer.Serialize(snapshot));
        }
        catch (InvalidOperationException)
        {
            // Pas de middleware de session (tests unitaires) : on garde le panier en mémoire.
        }
    }

    private static ListeCart Load(HttpContext httpContext)
    {
        var cart = new ListeCart();
        string? payload;
        try
        {
            payload = httpContext.Session.GetString(SessionKey);
        }
        catch (InvalidOperationException)
        {
            return cart;
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            return cart;
        }

        List<CartLine>? lines;
        try
        {
            lines = JsonSerializer.Deserialize<List<CartLine>>(payload);
        }
        catch (JsonException)
        {
            return cart;
        }

        if (lines is null)
        {
            return cart;
        }

        foreach (var line in lines)
        {
            cart.Items.Add(new Item(new Product
            {
                ProductId = line.ProductId,
                Name = line.Name ?? string.Empty,
                Price = line.Price,
                QteStock = line.QteStock,
                CategoryId = line.CategoryId,
                Image = line.Image,
                Category = line.CategoryName is null ? null : new Category { CategoryId = line.CategoryId, CategoryName = line.CategoryName }
            })
            {
                quantite = line.Quantity
            });
        }

        return cart;
    }

    private sealed class CartLine
    {
        public int ProductId { get; set; }
        public string? Name { get; set; }
        public float Price { get; set; }
        public int CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? Image { get; set; }
        public int QteStock { get; set; }
        public int Quantity { get; set; }
    }
}
