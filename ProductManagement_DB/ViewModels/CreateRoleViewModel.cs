using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.ViewModels;

/// <summary>Création d'un rôle.</summary>
public class CreateRoleViewModel
{
    [Required(ErrorMessage = "Le nom du rôle est obligatoire.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Le nom du rôle doit contenir entre 2 et 50 caractères.")]
    [Display(Name = "Rôle")]
    public string RoleName { get; set; } = string.Empty;
}
