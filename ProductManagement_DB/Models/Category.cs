using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.Models;

/// <summary>Catégorie d'articles.</summary>
public class Category
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Le nom de la catégorie est obligatoire.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "Le nom doit contenir entre 3 et 60 caractères.")]
    [Display(Name = "Nom")]
    public string CategoryName { get; set; } = string.Empty;

    public ICollection<Product>? Products { get; set; }
}
