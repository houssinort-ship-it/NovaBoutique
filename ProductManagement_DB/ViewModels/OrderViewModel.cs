using System.ComponentModel.DataAnnotations;
using System.Globalization;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.ViewModels;

/// <summary>Ligne de commande d'un panier.</summary>
public class CartItemViewModel
{
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public float Price { get; set; }

    public int ProductId { get; set; }

    public float LineTotal => Price * Quantity;
}

/// <summary>Formulaire de commande (adresse tunisienne, paiement, récapitulatif).</summary>
public class OrderViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Le nom doit contenir entre 3 et 120 caractères.")]
    [Display(Name = "Nom complet")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le numéro de téléphone est obligatoire.")]
    [RegularExpression(@"^(?:\+216[\s.-]?)?[24579](?:[\s.-]?\d){7}$",
        ErrorMessage = "Numéro tunisien invalide : 8 chiffres commençant par 2, 4, 5, 7 ou 9 (ex. 98 123 456).")]
    [Display(Name = "Téléphone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(180)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'adresse de livraison est obligatoire.")]
    [StringLength(250, MinimumLength = 10, ErrorMessage = "L'adresse doit contenir entre 10 et 250 caractères.")]
    [Display(Name = "Adresse de livraison")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ville est obligatoire.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "La ville doit contenir au moins 2 caractères.")]
    [Display(Name = "Ville")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le gouvernorat est obligatoire.")]
    [Display(Name = "Gouvernorat")]
    public string Governorate { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Les notes ne peuvent pas dépasser 1000 caractères.")]
    [Display(Name = "Notes (facultatif)")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "Le mode de paiement est obligatoire.")]
    [Display(Name = "Méthode de paiement")]
    public string PaymentMethod { get; set; } = "CashOnDelivery";

    /// <summary>Libellé français du mode de paiement choisi.</summary>
    public string PaymentLabel => PaymentMethod switch
    {
        "CashOnDelivery" => "Paiement à la livraison",
        "CardDemo" => "Carte bancaire (démo)",
        _ => PaymentMethod
    };

    public IReadOnlyList<string> Governorates => TunisianGovernorates.All;

    public List<CartItemViewModel> CartItems { get; set; } = new();

    public float Subtotal { get; set; }

    public float Shipping { get; set; }

    public float Discount { get; set; }

    public string? PromoCode { get; set; }

    public float TotalAmount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Governorate) && !TunisianGovernorates.IsValid(Governorate))
        {
            yield return new ValidationResult(
                "Choisissez un gouvernorat dans la liste.",
                new[] { nameof(Governorate) });
        }

        if (PaymentMethod is not ("CashOnDelivery" or "CardDemo"))
        {
            yield return new ValidationResult(
                "Choisissez un mode de paiement proposé.",
                new[] { nameof(PaymentMethod) });
        }
    }
}
