using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.ViewModels;

/// <summary>Formulaire de catégorie (création / modification) — évite l'over-posting sur l'entité.</summary>
public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Le nom de la catégorie est obligatoire.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "Le nom doit contenir entre 3 et 60 caractères.")]
    [Display(Name = "Nom de la catégorie")]
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>Nombre d'articles rattachés (affiché en lecture seule dans les listes).</summary>
    public int ProductCount { get; set; }
}
