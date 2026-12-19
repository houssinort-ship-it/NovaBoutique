using System.ComponentModel.DataAnnotations;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.ViewModels;

/// <summary>Formulaire d'ajout / modification d'une adresse enregistrée.</summary>
public class AddressFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Le nom doit contenir entre 3 et 120 caractères.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le numéro de téléphone est obligatoire.")]
    [RegularExpression(@"^(?:\+216[\s.-]?)?[24579](?:[\s.-]?\d){7}$",
        ErrorMessage = "Numéro tunisien invalide : 8 chiffres commençant par 2, 4, 5, 7 ou 9.")]
    [Display(Name = "Téléphone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse est obligatoire.")]
    [StringLength(250, MinimumLength = 10, ErrorMessage = "L'adresse doit contenir entre 10 et 250 caractères.")]
    [Display(Name = "Adresse")]
    public string AddressLine { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ville est obligatoire.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "La ville doit contenir au moins 2 caractères.")]
    [Display(Name = "Ville")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le gouvernorat est obligatoire.")]
    [Display(Name = "Gouvernorat")]
    public string Governorate { get; set; } = string.Empty;

    [Display(Name = "Adresse par défaut")]
    public bool IsDefault { get; set; }

    public IReadOnlyList<string> Governorates => TunisianGovernorates.All;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Governorate) && !TunisianGovernorates.IsValid(Governorate))
        {
            yield return new ValidationResult("Choisissez un gouvernorat dans la liste.", new[] { nameof(Governorate) });
        }
    }
}
