using System.ComponentModel.DataAnnotations;

namespace ProductManagement_DB.ViewModels;

/// <summary>Formulaire de contact.</summary>
public class ContactFormViewModel
{
    [Required(ErrorMessage = "Votre nom est obligatoire.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Le nom doit contenir au moins 2 caractères.")]
    [Display(Name = "Votre nom")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Votre e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(180)]
    [Display(Name = "Votre e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le sujet est obligatoire.")]
    [StringLength(160, MinimumLength = 3, ErrorMessage = "Le sujet doit contenir au moins 3 caractères.")]
    [Display(Name = "Sujet")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Votre message est obligatoire.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Le message doit contenir au moins 10 caractères.")]
    [Display(Name = "Message")]
    public string Message { get; set; } = string.Empty;
}
