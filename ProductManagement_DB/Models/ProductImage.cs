using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.Models;

/// <summary>
/// Vue supplémentaire d'un article : la galerie de la fiche produit.
/// La photo principale reste <see cref="Product.Image"/> ; ces lignes ajoutent les autres angles.
/// </summary>
public class ProductImage
{
    public int ProductImageId { get; set; }

    public int ProductId { get; set; }

    public Product? Product { get; set; }

    [Required(ErrorMessage = "Le fichier de l'image est obligatoire.")]
    [StringLength(260)]
    public string FileName { get; set; } = string.Empty;

    [StringLength(160)]
    public string? AltText { get; set; }

    /// <summary>Ordre d'affichage dans la galerie (0 = première vignette après la photo principale).</summary>
    public int Position { get; set; }
}
