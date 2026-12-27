using System.Security.Cryptography;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Email;
using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Services.Accounts;

public class AdminAccountService(UserManager<ApplicationUser> users,
    AccountRegistrationService registration, SmtpEmailSender emailSender)
{
    public async Task<string?> CreateAndEmailAsync(string name, string email, string loginLink,
        CancellationToken cancellationToken)
    {
        var temporaryPassword = CreateTemporaryPassword();
        var user = await users.FindByEmailAsync(email);
        IdentityResult result;

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                MustChangePassword = true
            };
            result = await registration.CreateAsync(user, name, temporaryPassword);
        }
        else
        {
            if (user.IsDeactivated || !user.MustChangePassword || !await users.IsInRoleAsync(user, AccountRoles.User))
            {
                return "An account already uses that email address.";
            }

            // Reissuing an invitation invalidates the previous temporary password.
            var resetToken = await users.GeneratePasswordResetTokenAsync(user);
            result = await users.ResetPasswordAsync(user, resetToken, temporaryPassword);
        }

        if (!result.Succeeded)
        {
            return string.Join(" ", result.Errors.Select(error => error.Description));
        }

        var sent = await emailSender.SendAsync(email, "Welcome to HobbyHub",
            $"Hello {name},\n\nYour email: {email}\nYour temporary password: {temporaryPassword}\n\nLog in here: {loginLink}\n\nYou will be asked to choose a new password.",
            cancellationToken, AccountEmailTemplates.Welcome(loginLink, name, email, temporaryPassword));

        return sent ? null : "The account is pending, but the email could not be sent. Submit Add user again to issue a new temporary password.";
    }

    // Easy to read and type, like Hobby-7KQ4-9MXT-WPR5. Letters and numbers that look the same (O 0, I 1) are left out.
    private static string CreateTemporaryPassword()
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        return $"Hobby-{RandomNumberGenerator.GetString(letters, 4)}-{RandomNumberGenerator.GetString(letters, 4)}-" +
               $"{RandomNumberGenerator.GetString(letters, 3)}{RandomNumberGenerator.GetString("23456789", 1)}";
    }
}
