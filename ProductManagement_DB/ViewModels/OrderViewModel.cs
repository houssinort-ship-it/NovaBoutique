using System.ComponentModel.DataAnnotations;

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

/// <summary>Formulaire de commande.</summary>
public class OrderViewModel
{
    [Required(ErrorMessage = "L'adresse de livraison est obligatoire.")]
    [StringLength(250, MinimumLength = 10, ErrorMessage = "L'adresse doit contenir entre 10 et 250 caractères.")]
    [Display(Name = "Adresse de livraison")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mode de paiement est obligatoire.")]
    [Display(Name = "Méthode de paiement")]
    public string PaymentMethod { get; set; } = "CreditCard";

    public float TotalAmount { get; set; }

    public List<CartItemViewModel> CartItems { get; set; } = new();
}
