namespace ProductManagement_DB.ViewModels;

/// <summary>Formulaire de modification d'un article : ajoute le chemin de l'image existante.</summary>
public class EditViewModel : CreateViewModel
{
    public string? ExistingImagePath { get; set; }
}
