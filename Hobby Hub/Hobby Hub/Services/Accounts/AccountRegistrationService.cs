using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

public class AccountRegistrationService(ApplicationDbContext database, UserManager<ApplicationUser> users)
{
    public async Task<IdentityResult> CreateAsync(ApplicationUser user, string name, string password, string role = AccountRoles.User, Organizer? organizer = null)
    {
        // Save the account, profile and role together.
        await using var transaction = await database.Database.BeginTransactionAsync();
        if (organizer is not null && await database.Organizers.AnyAsync(row => row.Email == organizer.Email))
            return IdentityResult.Failed(new IdentityError
            {
                Description = "This email is already on file for an organizer. Contact HobbyHub for help linking your account."
            });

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
        if (organizer is not null)
        {
            organizer.IdentityUserId = user.Id;
            database.Organizers.Add(organizer);
        }
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return IdentityResult.Success;
    }
}
