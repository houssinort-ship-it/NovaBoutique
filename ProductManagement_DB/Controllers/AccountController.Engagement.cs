using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Controllers;

/// <summary>
/// Compte client : profil, mot de passe, mot de passe oublié et adresses enregistrées.
/// (Suite de <see cref="AccountController"/> ; champs et helpers partagés.)</summary>
public partial class AccountController
{
    // ---------------------------------------------------------------- Profil

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            FavoriteCount = await wishlistService.CountAsync(user.Id, cancellationToken),
            AddressCount = (await addressService.ListAsync(user.Id, cancellationToken)).Count
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model, CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            model.Email = user.Email ?? string.Empty;
            model.FavoriteCount = await wishlistService.CountAsync(user.Id, cancellationToken);
            model.AddressCount = (await addressService.ListAsync(user.Id, cancellationToken)).Count;
            return View(model);
        }

        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : NormalizePhone(model.PhoneNumber);
        var result = await userManager.UpdateAsync(user);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? "Vos coordonnées ont été mises à jour."
            : "La mise à jour a échoué. Vérifiez le numéro de téléphone.";

        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (result.Succeeded)
        {
            await signInManager.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "Votre mot de passe a été modifié.";
            return RedirectToAction(nameof(Profile));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
        }

        return View(model);
    }

    // ---------------------------------------------------- Mot de passe oublié

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action(nameof(ResetPassword), "Account",
                new { email = model.Email, token }, Request.Scheme) ?? string.Empty;

            await emailSender.SendPasswordResetAsync(model.Email, link, HttpContext.RequestAborted);
        }

        // Message identique que le compte existe ou non (on n'indique pas la présence d'un e-mail).
        TempData["SuccessMessage"] = "Si un compte correspond à cette adresse, un lien de réinitialisation vient d'être envoyé.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ResetPassword(string email, string token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            TempData["ErrorMessage"] = "Ce lien de réinitialisation n'est pas valide.";
            return RedirectToAction(nameof(Login));
        }

        var result = await userManager.ResetPasswordAsync(user, model.Token, model.Password);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Votre mot de passe a été réinitialisé. Vous pouvez vous connecter.";
            return RedirectToAction(nameof(Login));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
        }

        return View(model);
    }

    // ---------------------------------------------------- Adresses enregistrées

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Addresses(int? edit, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var addresses = await addressService.ListAsync(userId, cancellationToken);
        var form = new AddressFormViewModel { Governorate = "Tunis" };

        if (edit.HasValue)
        {
            var existing = await addressService.GetAsync(edit.Value, userId, cancellationToken);
            if (existing is not null)
            {
                form = new AddressFormViewModel
                {
                    Id = existing.Id,
                    FullName = existing.FullName,
                    Phone = existing.Phone,
                    AddressLine = existing.AddressLine,
                    City = existing.City,
                    Governorate = existing.Governorate,
                    IsDefault = existing.IsDefault
                };
            }
        }

        return View(new AddressesViewModel { Addresses = addresses, Form = form });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress(AddressFormViewModel form, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var addresses = await addressService.ListAsync(userId, cancellationToken);
            return View("Addresses", new AddressesViewModel { Addresses = addresses, Form = form });
        }

        if (form.Id > 0)
        {
            var updated = await addressService.UpdateAsync(form.Id, userId, form, cancellationToken);
            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated
                ? "Votre adresse a été mise à jour."
                : "Cette adresse est introuvable.";
        }
        else
        {
            await addressService.AddAsync(userId, form, cancellationToken);
            TempData["SuccessMessage"] = "Votre adresse a été enregistrée.";
        }

        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(userId) && await addressService.DeleteAsync(id, userId, cancellationToken))
        {
            TempData["SuccessMessage"] = "Adresse supprimée.";
        }

        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id, CancellationToken cancellationToken)
    {
        var userId = userManager.GetUserId(User);
        if (!string.IsNullOrEmpty(userId) && await addressService.SetDefaultAsync(id, userId, cancellationToken))
        {
            TempData["SuccessMessage"] = "Adresse par défaut mise à jour.";
        }

        return RedirectToAction(nameof(Addresses));
    }

    private static string NormalizePhone(string phone) =>
        phone.Replace(" ", string.Empty).Replace(".", string.Empty).Replace("-", string.Empty).Trim();
}
