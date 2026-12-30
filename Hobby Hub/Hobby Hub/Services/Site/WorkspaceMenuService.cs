using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Reads what the sidebar and the header of the admin and organizer pages show.
public class WorkspaceMenuService(ApplicationDbContext database, WorkspaceActivityService activities,
    OrganizerSettlementService settlements)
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
                requests.Count(row => row.NeedsAdmin), (await settlements.ReadDashboardTotalsAsync(token)).Ready, messages);
        }

        var organizer = await database.Organizers.AsNoTracking()
            .Where(row => row.IdentityUserId != null && row.IdentityUserId == accountId && row.IsActive)
            .Select(row => new { row.OrganizerId, row.BusinessName }).SingleOrDefaultAsync(token);
        if (organizer is null) return new WorkspaceMenuView(profile?.FullName ?? "Organizer", false, hasPhoto, 0, 0, 0);

        var own = await activities.ReadAsync(organizer.OrganizerId, token);
        // New means the same as for the bell: it came after the last "Mark all as read", in the last 30 days.
        var read = await database.Users.Where(row => row.Id == accountId)
            .Select(row => row.NotificationsReadThrough).SingleOrDefaultAsync(token);
        var since = DateTime.UtcNow.AddDays(-30);
        if (read?.UtcDateTime > since) since = read.Value.UtcDateTime;
        var money = await database.OrganizerPayouts.CountAsync(payout => payout.Status == "Paid" && payout.CreatedAt > since &&
            database.Activities.Any(activity => activity.ActivityId == payout.ActivityId && activity.OrganizerId == organizer.OrganizerId), token);
        var answers = await database.OrganizerUpdates.CountAsync(update => update.OrganizerId == organizer.OrganizerId &&
            update.ContactMessageId != null && update.CreatedAt > since, token);
        return new WorkspaceMenuView(organizer.BusinessName, false, hasPhoto, own.Count(row => row.NeedsOrganizer), money, answers);
    }
}
