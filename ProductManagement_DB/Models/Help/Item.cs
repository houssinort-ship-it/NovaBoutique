namespace ProductManagement_DB.Models.Help;

/// <summary>
/// Ligne du panier : un article et la quantité choisie.
/// </summary>
public class Item
{
    public int quantite { get; set; }

    // Il mémorise l'identifiant du produit même lorsque la référence naviguée
    // n'est pas (encore) chargée.
    private int _ProduitId;

    public Product _product = null!;

    public Product Prod
    {
        get => _product;
        set
        {
            _product = value;
            _ProduitId = value?.ProductId ?? 0;
        }
    }

    public int ProductId => _product?.ProductId ?? _ProduitId;

    public string Description => _product.Name;

    public float UnitPrice => _product.EffectivePrice;

    public int categoryId => _product.CategoryId;

    public Category? category => _product.Category;

    public float TotalPrice => _product.Price * quantite;

    public Item()
    {
    }

    public Item(Product p)
    {
        Prod = p;
    }

    public bool Equals(Item item) => item.ProductId == ProductId;
}
