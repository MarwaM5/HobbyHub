using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Services.Accounts;

public class AccountRegistrationService(ApplicationDbContext database, UserManager<ApplicationUser> users)
{
    public async Task<IdentityResult> CreateAsync(ApplicationUser user, string name, string password, string role = AccountRoles.User)
    {
        // Save the account, profile and role together.
        await using var transaction = await database.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return result;
        }

        result = await users.AddToRoleAsync(user, role);
        if (!result.Succeeded)
        {
            return result;
        }

        database.UserProfiles.Add(new UserProfile { IdentityUserId = user.Id, FullName = name });
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return IdentityResult.Success;
    }
}
