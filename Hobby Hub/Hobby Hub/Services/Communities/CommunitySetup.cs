using System.Data;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Communities;

public static class CommunitySetup
{
    public static Community CreateFor(Hobby hobby) => new()
    {
        Hobby = hobby,
        Name = hobby.Name + " Community",
        Description = "",
        Status = "Active"
    };

    public static async Task<int> SeedAsync(ApplicationDbContext database)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var missing = await database.Hobbies.Where(hobby =>
            !database.Communities.Any(community => community.HobbyId == hobby.HobbyId)).ToListAsync();
        database.Communities.AddRange(missing.Select(CreateFor));
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return missing.Count;
    }

    public static async Task SeedMembersAsync(UserManager<ApplicationUser> users,
        AccountRegistrationService registration, string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set Communities:TestMemberPassword before creating test members.");

        foreach (var number in new[] { 1, 2 })
        {
            var email = $"community-member-{number}@hobbyhub.test";
            if (await users.FindByEmailAsync(email) is not null)
            {
                Console.WriteLine($"Test member already exists: {email}");
                continue;
            }
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await registration.CreateAsync(user, $"Community Tester {number}", password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
            Console.WriteLine($"Created test member: {email}");
        }
    }
}
