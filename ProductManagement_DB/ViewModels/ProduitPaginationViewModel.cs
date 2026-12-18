using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>
/// Modèle de pagination des articles.
/// </summary>
public class ProduitPaginationViewModel
{
    public List<Product> Products { get; set; } = new();

    public int PageActuelle { get; set; } = 1;

    public int TotalPages { get; set; } = 1;

    public int TotalProduits { get; set; }

    public int PageSize { get; set; } = 4;

    public bool HasPrevious => PageActuelle > 1;

    public bool HasNext => PageActuelle < TotalPages;
}
