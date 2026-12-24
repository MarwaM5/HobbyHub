using System.ComponentModel.DataAnnotations;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Email;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class AccountDemoController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    AccountRegistrationService registration,
    SmtpEmailSender emailSender,
    IConfiguration configuration) : Controller
{
    [HttpGet("/pages/login/login.html")]
    public IActionResult Login(string? returnUrl) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost("/pages/login/login.html")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var user = await users.FindByEmailAsync(form.Email.Trim());
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Check your email and password.");
            return View(form);
        }

        if (user.IsDeactivated)
        {
            ModelState.AddModelError(string.Empty, "This account is deactivated. Contact HobbyHub for help.");
            return View(form);
        }

        var result = await signIn.PasswordSignInAsync(user, form.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            var message = result.IsLockedOut
                ? "Too many attempts. Please try again later."
                : "Check your email and password, and confirm your email before logging in.";
            ModelState.AddModelError(string.Empty, message);
            return View(form);
        }

        if (user.MustChangePassword)
        {
            return Redirect(TemporaryPasswordMiddleware.ChangePasswordPath);
        }

        if (await users.IsInRoleAsync(user, AccountRoles.Organizer))
            return Redirect("/organizer");

        if (Url.IsLocalUrl(form.ReturnUrl))
        {
            return LocalRedirect(form.ReturnUrl);
        }

        var isAdmin = await users.IsInRoleAsync(user, AccountRoles.Admin);
        return Redirect(isAdmin ? "/admin/dashboard/dashboard.html" : "/pages/dashboard/dashboard.html?u=1");
    }

    [HttpGet("/pages/login/access-denied")]
    public IActionResult AccessDenied(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction(nameof(Login), new { returnUrl });

        // The page names the open account and offers a safe way to change it.
        Response.StatusCode = StatusCodes.Status403Forbidden;
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View();
    }

    [HttpPost("/pages/login/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(string? returnUrl = null)
    {
        HttpContext.Session.Clear();
        await signIn.SignOutAsync();
        // "Use a member account": log in again, then continue to the page that was refused.
        if (Url.IsLocalUrl(returnUrl))
            return RedirectToAction(nameof(Login), new { returnUrl });

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("/pages/signup/signup.html")]
    public IActionResult Signup(bool registerAsOrganizer = false) =>
        View(new SignupViewModel { RegisterAsOrganizer = registerAsOrganizer });

    [HttpPost("/pages/signup/signup.html")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Signup(SignupViewModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var role = form.RegisterAsOrganizer ? AccountRoles.Organizer : AccountRoles.User;
        var businessName = form.BusinessName?.Trim();
        if (form.RegisterAsOrganizer)
        {
            if (businessName is not { Length: >= 2 } || !businessName.Any(char.IsLetter))
                ModelState.AddModelError(nameof(form.BusinessName), "Enter a business or organization name.");
            if (form.Phone is null || !JordanianMobile.IsValid(form.Phone))
                ModelState.AddModelError(nameof(form.Phone), JordanianMobile.ErrorMessage);
            if (!ModelState.IsValid) return View(form);
        }

        if (!TryGetPublicOrigin(out var publicOrigin))
        {
            ModelState.AddModelError(string.Empty, "Account links are unavailable. Please try again later.");
            return View(form);
        }

        var user = await users.FindByEmailAsync(form.Email);
        if (user is null)
        {
            user = new ApplicationUser { Email = form.Email, UserName = form.Email };
            var organizer = form.RegisterAsOrganizer ? new Organizer
            {
                BusinessName = businessName!, ContactName = form.Name, Email = form.Email.ToLowerInvariant(),
                Phone = form.Phone!, PreferredContact = "Email", IsActive = true, CreatedAt = DateTime.UtcNow
            } : null;
            var result = await registration.CreateAsync(user, form.Name, form.Password, role, organizer);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(form);
            }
        }
        else if (user.EmailConfirmed || user.MustChangePassword ||
                 !await users.IsInRoleAsync(user, role) ||
                 !await users.CheckPasswordAsync(user, form.Password))
        {
            ModelState.AddModelError(nameof(form.Email), "This email can't be used to sign up. Try logging in.");
            return View(form);
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = CreateAccountLink(nameof(ConfirmEmail), user.Id, token, publicOrigin);
        if (link is null)
        {
            return StatusCode(500);
        }

        var sent = await emailSender.SendAsync(form.Email, "Confirm your HobbyHub account",
            $"Open this link to confirm your HobbyHub account:\n\n{link}", cancellationToken, AccountEmailTemplates.ConfirmEmail(link));

        TempData["SignupMessage"] = sent
            ? "Check your email for a link to confirm your account."
            : "We couldn't send the confirmation email. Submit the form again with the same email and password to retry.";
        return RedirectToAction(nameof(Signup), new { registerAsOrganizer = form.RegisterAsOrganizer ? true : (bool?)null });
    }

    [HttpGet("/pages/signup/confirm-email")]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            return InvalidConfirmLink();
        }

        var user = await users.FindByIdAsync(userId);
        if (user is null || !(await users.ConfirmEmailAsync(user, token)).Succeeded)
        {
            return InvalidConfirmLink();
        }

        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        ViewData["EmailConfirmed"] = true;
        return View(nameof(Signup), new SignupViewModel());
    }

    [HttpPost("/pages/login/forgot-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(string? email, CancellationToken cancellationToken)
    {
        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
        {
            TempData["ForgotError"] = "Enter a valid email address.";
            return RedirectToAction(nameof(Login));
        }

        if (TryGetPublicOrigin(out var origin))
        {
            var user = await users.FindByEmailAsync(email);
            if (user is { EmailConfirmed: true, MustChangePassword: false, IsDeactivated: false })
            {
                var token = await users.GeneratePasswordResetTokenAsync(user);
                var link = CreateAccountLink(nameof(ResetPassword), user.Id, token, origin);
                if (link is not null)
                {
                    await emailSender.SendAsync(email, "Reset your HobbyHub password",
                        $"Open this link to reset your HobbyHub password:\n\n{link}", cancellationToken,
                        AccountEmailTemplates.ResetPassword(link));
                }
            }
        }

        // Give the same response for existing and unknown email addresses.
        TempData["ForgotMessage"] = "If an eligible account uses that address, check your email for a password reset link.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet("/pages/login/reset-password")]
    public async Task<IActionResult> ResetPassword(string? userId, string? token)
    {
        ProtectResetLink();
        var user = string.IsNullOrEmpty(userId) ? null : await users.FindByIdAsync(userId);
        if (user is not { EmailConfirmed: true, MustChangePassword: false, IsDeactivated: false } ||
            string.IsNullOrEmpty(token) ||
            !await users.VerifyUserTokenAsync(user, users.Options.Tokens.PasswordResetTokenProvider,
                UserManager<ApplicationUser>.ResetPasswordTokenPurpose, token))
        {
            return InvalidResetLink();
        }

        return ShowResetPassword(new ResetPasswordViewModel { UserId = user.Id, Token = token });
    }

    [HttpPost("/pages/login/reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel form)
    {
        ProtectResetLink();
        if (!ModelState.IsValid)
        {
            return ShowResetPassword(form);
        }

        var user = await users.FindByIdAsync(form.UserId);
        if (user is not { EmailConfirmed: true, MustChangePassword: false, IsDeactivated: false })
        {
            return InvalidResetLink();
        }

        // A successful email reset also clears the previous login lockout.
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;
        var result = await users.ResetPasswordAsync(user, form.Token, form.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == "InvalidToken"))
            {
                return InvalidResetLink();
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return ShowResetPassword(form);
        }

        TempData["LoginMessage"] = "Your password was updated. Log in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    private void ProtectResetLink()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
    }

    private IActionResult InvalidResetLink()
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return ShowResetPassword(new ResetPasswordViewModel());
    }

    private IActionResult ShowResetPassword(ResetPasswordViewModel form)
    {
        ViewData["ResetPassword"] = form;
        return View(nameof(Login), new LoginViewModel());
    }

    private IActionResult InvalidConfirmLink()
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;
        ViewData["ConfirmLinkFailed"] = true;
        return View(nameof(Signup), new SignupViewModel());
    }

    private bool TryGetPublicOrigin(out Uri? origin)
    {
        origin = null;
        var url = configuration["Accounts:PublicBaseUrl"];
        return string.IsNullOrWhiteSpace(url) ||
            (Uri.TryCreate(url, UriKind.Absolute, out origin) &&
             origin.Scheme == Uri.UriSchemeHttps && origin.UserInfo.Length == 0 &&
             origin.Query.Length == 0 && origin.Fragment.Length == 0);
    }

    private string? CreateAccountLink(string action, string userId, string token, Uri? origin)
    {
        var route = new { userId, token };
        return origin is null
            ? Url.Action(action, "AccountDemo", route, Request.Scheme)
            : Url.Action(action, "AccountDemo", route, origin.Scheme, origin.Authority);
    }
}
