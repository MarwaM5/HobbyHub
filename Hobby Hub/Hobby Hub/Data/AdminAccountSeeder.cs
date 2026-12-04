using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Data;

public static class AdminAccountSeeder
{
    public static async Task SeedAsync(IConfiguration configuration, UserManager<ApplicationUser> users,
        AccountRegistrationService registration)
    {
        var email = configuration["AdminBootstrap:Email"]?.Trim();
        var password = configuration["AdminBootstrap:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set AdminBootstrap:Email and AdminBootstrap:Password before creating the admin.");
        }

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (await users.IsInRoleAsync(existing, AccountRoles.Admin))
            {
                return;
            }
            throw new InvalidOperationException("That address already has a member account. Use a separate admin address.");
        }

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await registration.CreateAsync(user, "HobbyHub Admin", password, AccountRoles.Admin);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
