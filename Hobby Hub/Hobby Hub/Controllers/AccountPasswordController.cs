using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

// Changes the password from the profile page of an organizer or an administrator.
// The first change of a temporary password stays in ChangePasswordController.
[Authorize(Roles = AccountRoles.Organizer + "," + AccountRoles.Admin)]
public class AccountPasswordController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpPost("/account/password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Change(ChangePasswordViewModel form)
    {
        var profile = User.IsInRole(AccountRoles.Admin) ? "/admin/profile#password" : "/organizer/profile#password";
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!ModelState.IsValid)
        {
            TempData["PasswordError"] = "Fill in the three fields. The new password must be the same twice.";
            return Redirect(profile);
        }

        var result = await users.ChangePasswordAsync(user, form.CurrentPassword, form.NewPassword);
        if (!result.Succeeded)
        {
            TempData["PasswordError"] = string.Join(" ", result.Errors.Select(error => error.Description));
            return Redirect(profile);
        }

        // A new password ends the old sessions, so this browser gets a fresh sign-in.
        await signIn.RefreshSignInAsync(user);
        TempData["PasswordSaved"] = "Your password was changed.";
        return Redirect(profile);
    }
}
