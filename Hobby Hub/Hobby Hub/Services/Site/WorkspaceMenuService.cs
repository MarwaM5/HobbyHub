using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Reads what the sidebar and the header of the admin and organizer pages show.
public class WorkspaceMenuService(ApplicationDbContext database, WorkspaceActivityService activities)
{
    public async Task<WorkspaceMenuView> ReadAsync(ClaimsPrincipal user, CancellationToken token)
    {
        var accountId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = await database.UserProfiles.AsNoTracking()
            .Where(row => row.IdentityUserId == accountId)
            .Select(row => new { row.FullName, row.ProfileImage }).SingleOrDefaultAsync(token);
        var hasPhoto = ProfilePhotoStorage.ExistingPath(profile?.ProfileImage) is not null;

        if (user.IsInRole(AccountRoles.Admin))
        {
            var requests = await activities.ReadAsync(null, token);
            var messages = await database.ContactMessages.CountAsync(message => message.Status == "New", token);
            return new WorkspaceMenuView(profile?.FullName ?? "HobbyHub Admin", true, hasPhoto,
                requests.Count(row => row.NeedsAdmin), messages);
        }

        var organizer = await database.Organizers.AsNoTracking()
            .Where(row => row.IdentityUserId != null && row.IdentityUserId == accountId && row.IsActive)
            .Select(row => new { row.OrganizerId, row.BusinessName }).SingleOrDefaultAsync(token);
        if (organizer is null) return new WorkspaceMenuView(profile?.FullName ?? "Organizer", false, hasPhoto, 0, 0);

        var own = await activities.ReadAsync(organizer.OrganizerId, token);
        return new WorkspaceMenuView(organizer.BusinessName, false, hasPhoto, own.Count(row => row.NeedsOrganizer), 0);
    }
}
