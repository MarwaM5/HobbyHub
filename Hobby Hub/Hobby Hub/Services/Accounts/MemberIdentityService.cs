using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

public class MemberIdentityService(ApplicationDbContext database)
{
    public async Task<MemberIdentityViewModel> GetAsync(ClaimsPrincipal account)
    {
        var accountId = account.FindFirstValue(ClaimTypes.NameIdentifier);
        var identity = await database.UserProfiles.AsNoTracking()
            .Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => new MemberIdentityViewModel(profile.FullName, profile.IdentityUser.Email ?? ""))
            .SingleOrDefaultAsync();

        return identity ?? new MemberIdentityViewModel("Member", account.Identity?.Name ?? "");
    }
}
