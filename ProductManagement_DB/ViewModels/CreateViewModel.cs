using System.ComponentModel.DataAnnotations;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

/// <summary>
/// Formulaire de création d'un article.
/// Les règles de validation sont portées par les attributs DataAnnotations.
/// </summary>
public class CreateViewModel
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Le nom de l'article est obligatoire.")]
    [StringLength(50, MinimumLength = 5, ErrorMessage = "Le nom doit contenir entre 5 et 50 caractères.")]
    [Display(Name = "Nom de l’article")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prix est obligatoire.")]
    [Range(0, 999999, ErrorMessage = "Le prix doit être compris entre 0 et 999999.")]
    [Display(Name = "Prix en dinar :")]
    public float Price { get; set; }

    [Required(ErrorMessage = "La quantité est obligatoire.")]
    [Range(0, int.MaxValue, ErrorMessage = "La quantité ne peut pas être négative.")]
    [Display(Name = "Quantité en unité :")]
    public int QteStock { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Le seuil d'alerte ne peut pas être négatif.")]
    [Display(Name = "Seuil d'alerte stock :")]
    public int StockAlertThreshold { get; set; } = 5;

    [Required(ErrorMessage = "La catégorie est obligatoire.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veuillez choisir une catégorie.")]
    [Display(Name = "Catégorie")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    [Display(Name = "Image :")]
    public IFormFile? ImagePath { get; set; }
}
