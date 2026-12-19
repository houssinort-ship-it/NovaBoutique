using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Data;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Administration des rôles et des comptes. Accès réservé au rôle Admin.
/// </summary>
[Authorize(Roles = "Admin")]
public partial class AdminController : Controller
{
    private readonly RoleManager<IdentityRole> roleManager;
    private readonly UserManager<IdentityUser> userManager;
    private readonly ILogger<AdminController> logger;

    public AdminController(
        RoleManager<IdentityRole> roleManager,
        UserManager<IdentityUser> userManager,
        ILogger<AdminController> logger)
    {
        this.roleManager = roleManager;
        this.userManager = userManager;
        this.logger = logger;
    }

    // ---------------------------------------------------------------- Rôles

    [HttpGet]
    public IActionResult CreateRole() => View(new CreateRoleViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(CreateRoleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var role = new IdentityRole { Name = model.RoleName.Trim() };
        var result = await roleManager.CreateAsync(role);

        if (result.Succeeded)
        {
            logger.LogInformation("Rôle {Role} créé par {User}.", role.Name, User.Identity?.Name);
            TempData["SuccessMessage"] = $"Le rôle « {role.Name} » a été créé.";
            return RedirectToAction(nameof(ListRoles));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ListRoles(CancellationToken cancellationToken = default)
    {
        var roles = await roleManager.Roles.OrderBy(r => r.Name).ToListAsync(cancellationToken);

        // Nombre d'utilisateurs par rôle, pour affichage.
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in roles.Where(r => r.Name is not null))
        {
            var users = await userManager.GetUsersInRoleAsync(role.Name!);
            counts[role.Name!] = users.Count;
        }

        ViewData["UserCounts"] = counts;
        return View(roles);
    }

    [HttpGet]
    public async Task<IActionResult> EditRole(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            ViewData["ErrorMessage"] = $"Le rôle d'identifiant « {id} » est introuvable.";
            return View("NotFound");
        }

        var model = new EditRoleViewModel
        {
            Id = role.Id,
            RoleName = role.Name ?? string.Empty
        };

        foreach (var user in userManager.Users.ToList())
        {
            if (role.Name is not null && await userManager.IsInRoleAsync(user, role.Name))
            {
                model.Users.Add(user.UserName ?? user.Email ?? user.Id);
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRole(EditRoleViewModel model)
    {
        var role = await roleManager.FindByIdAsync(model.Id);
        if (role is null)
        {
            ViewData["ErrorMessage"] = $"Le rôle d'identifiant « {model.Id} » est introuvable.";
            return View("NotFound");
        }

        if (!ModelState.IsValid)
        {
            model.Users = await GetUserNamesInRoleAsync(role);
            return View(model);
        }

        role.Name = model.RoleName.Trim();
        var result = await roleManager.UpdateAsync(role);

        if (result.Succeeded)
        {
            logger.LogInformation("Rôle {Role} mis à jour par {User}.", role.Name, User.Identity?.Name);
            TempData["SuccessMessage"] = $"Le rôle « {role.Name} » a été mis à jour.";
            return RedirectToAction(nameof(ListRoles));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        model.Users = await GetUserNamesInRoleAsync(role);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(string id)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null)
        {
            ViewData["ErrorMessage"] = $"Le rôle d'identifiant « {id} » est introuvable.";
            return View("NotFound");
        }

        if (DbSeeder.Roles.Contains(role.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = $"Le rôle système « {role.Name} » ne peut pas être supprimé.";
            return RedirectToAction(nameof(ListRoles));
        }

        var result = await roleManager.DeleteAsync(role);
        if (result.Succeeded)
        {
            logger.LogInformation("Rôle {Role} supprimé par {User}.", role.Name, User.Identity?.Name);
            TempData["SuccessMessage"] = $"Le rôle « {role.Name} » a été supprimé.";
            return RedirectToAction(nameof(ListRoles));
        }

        TempData["ErrorMessage"] = string.Join(" | ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(ListRoles));
    }

    // ------------------------------------------------ Utilisateurs d'un rôle

    [HttpGet]
    public async Task<IActionResult> EditUsersInRole(string roleId)
    {
        ViewBag.roleId = roleId;

        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null)
        {
            ViewData["ErrorMessage"] = $"Le rôle d'identifiant « {roleId} » est introuvable.";
            return View("NotFound");
        }

        ViewBag.roleName = role.Name;

        var model = new List<UserRoleViewModel>();
        foreach (var user in userManager.Users.OrderBy(u => u.UserName).ToList())
        {
            model.Add(new UserRoleViewModel
            {
                UserId = user.Id,
                UserName = user.UserName ?? user.Id,
                Email = user.Email ?? string.Empty,
                IsSelected = role.Name is not null && await userManager.IsInRoleAsync(user, role.Name)
            });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUsersInRole(List<UserRoleViewModel> model, string roleId)
    {
        var role = await roleManager.FindByIdAsync(roleId);
        if (role is null || role.Name is null)
        {
            ViewData["ErrorMessage"] = $"Le rôle d'identifiant « {roleId} » est introuvable.";
            return View("NotFound");
        }

        for (var i = 0; i < model.Count; i++)
        {
            var user = await userManager.FindByIdAsync(model[i].UserId);
            if (user is null)
            {
                continue;
            }

            var isInRole = await userManager.IsInRoleAsync(user, role.Name);
            IdentityResult? result = null;

            if (model[i].IsSelected && !isInRole)
            {
                result = await userManager.AddToRoleAsync(user, role.Name);
            }
            else if (!model[i].IsSelected && isInRole)
            {
                // On empêche de retirer le dernier administrateur du rôle Admin.
                if (string.Equals(role.Name, DbSeeder.AdminRole, StringComparison.OrdinalIgnoreCase)
                    && (await userManager.GetUsersInRoleAsync(role.Name)).Count <= 1)
                {
                    TempData["ErrorMessage"] = "Impossible de retirer le dernier administrateur du rôle Admin.";
                    return RedirectToAction(nameof(EditRole), new { id = roleId });
                }

                result = await userManager.RemoveFromRoleAsync(user, role.Name);
            }

            if (result is { Succeeded: false })
            {
                TempData["ErrorMessage"] = string.Join(" | ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(EditRole), new { id = roleId });
            }
        }

        logger.LogInformation("Rôles du groupe {Role} mis à jour par {User}.", role.Name, User.Identity?.Name);
        TempData["SuccessMessage"] = $"Les utilisateurs du rôle « {role.Name} » ont été mis à jour.";
        return RedirectToAction(nameof(EditRole), new { Id = roleId });
    }

    // ------------------------------------------------------- Comptes

    [HttpGet]
    public async Task<IActionResult> Users(CancellationToken cancellationToken = default)
    {
        var model = new List<UserListItemViewModel>();

        foreach (var user in userManager.Users.AsEnumerable())
        {
            var roles = await userManager.GetRolesAsync(user);
            model.Add(new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Roles = roles.OrderBy(r => r).ToList(),
                IsLockedOut = user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.UtcNow,
                LockoutEnd = user.LockoutEnd
            });
        }

        return View(model);
    }

    private async Task<List<string>> GetUserNamesInRoleAsync(IdentityRole role)
    {
        var users = new List<string>();
        if (role.Name is null)
        {
            return users;
        }

        foreach (var user in userManager.Users.ToList())
        {
            if (await userManager.IsInRoleAsync(user, role.Name))
            {
                users.Add(user.UserName ?? user.Id);
            }
        }

        return users;
    }
}
