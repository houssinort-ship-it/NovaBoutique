namespace ProductManagement_DB.ViewModels;

/// <summary>Ligne de la liste « ajouter / retirer des utilisateurs d'un rôle ».</summary>
public class UserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsSelected { get; set; }
}
