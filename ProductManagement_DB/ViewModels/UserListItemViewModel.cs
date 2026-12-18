namespace ProductManagement_DB.ViewModels;

/// <summary>Utilisateur et rôles, pour l'écran d'administration des comptes.</summary>
public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();

    public bool IsLockedOut { get; set; }

    public DateTimeOffset? LockoutEnd { get; set; }
}
