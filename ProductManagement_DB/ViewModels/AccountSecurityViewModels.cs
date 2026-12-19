using System.ComponentModel.DataAnnotations;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.ViewModels;

public class ProfileViewModel
{
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^(?:\+216[\s.-]?)?[24579](?:[\s.-]?\d){7}$",
        ErrorMessage = "Numéro tunisien invalide : 8 chiffres commençant par 2, 4, 5, 7 ou 9.")]
    [Display(Name = "Téléphone")]
    public string? PhoneNumber { get; set; }

    public int FavoriteCount { get; set; }

    public int AddressCount { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Le mot de passe actuel est obligatoire.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nouveau mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le nouveau mot de passe doit contenir au moins 6 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le nouveau mot de passe")]
    [Compare(nameof(NewPassword), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nouveau mot de passe est obligatoire.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirmer le mot de passe")]
    [Compare(nameof(Password), ErrorMessage = "Les deux mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Page « Mes adresses » : liste + formulaire d'ajout / modification.</summary>
public class AddressesViewModel
{
    public IReadOnlyList<Address> Addresses { get; set; } = Array.Empty<Address>();

    public AddressFormViewModel Form { get; set; } = new();

    public bool IsEditing => Form.Id > 0;
}
