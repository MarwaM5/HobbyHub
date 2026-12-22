using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;

namespace Hobby_Hub.Data
{
    public static class IdentityRoleSeeder
    {
        public static async Task SeedAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roleNames = [AccountRoles.Admin, AccountRoles.User, AccountRoles.Organizer];

            foreach (var roleName in roleNames)
            {
                if (await roleManager.RoleExistsAsync(roleName))
                {
                    continue;
                }

                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Could not create the '{roleName}' role: {errors}");
                }
            }
        }
    }
}
