using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize]
[Route(TemporaryPasswordMiddleware.ChangePasswordPath)]
public class ChangePasswordController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await users.GetUserAsync(User);
        if (user?.MustChangePassword != true)
        {
            return Redirect("/pages/dashboard/dashboard.html");
        }

        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ChangePasswordViewModel form)
    {
        var user = await users.GetUserAsync(User);
        if (user?.MustChangePassword != true)
        {
            return Redirect("/pages/dashboard/dashboard.html");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        if (form.CurrentPassword == form.NewPassword)
        {
            ModelState.AddModelError(string.Empty, "Choose a different password from your temporary password.");
            return View(form);
        }

        // Identity saves this flag when it saves the new password.
        user.MustChangePassword = false;
        var result = await users.ChangePasswordAsync(user, form.CurrentPassword, form.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(form);
        }

        await signIn.RefreshSignInAsync(user);
        return Redirect("/pages/dashboard/dashboard.html");
    }
}
