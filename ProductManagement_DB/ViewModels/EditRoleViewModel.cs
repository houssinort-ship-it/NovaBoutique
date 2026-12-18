using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.ViewModels;

/// <summary>Modification d'un rôle et de ses utilisateurs.</summary>
public class EditRoleViewModel
{
    public EditRoleViewModel()
    {
        Users = new List<string>();
    }

    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom du rôle est obligatoire.")]
    [Display(Name = "Rôle")]
    public string RoleName { get; set; } = string.Empty;

    public List<string> Users { get; set; }
}
