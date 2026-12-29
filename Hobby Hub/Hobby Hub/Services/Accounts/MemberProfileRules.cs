using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

// Small changes of the member's own account. The pages and Hobi use the same rules.
public static class MemberProfileRules
{
    public static bool IsValidName(string? name) => name is { Length: >= 2 and <= 120 };

    // A new number has to be confirmed again.
    public static void SetPhone(UserProfile profile, string? phone)
    {
        if (profile.IdentityUser.PhoneNumber == phone) return;
        profile.IdentityUser.PhoneNumber = phone;
        profile.IdentityUser.PhoneNumberConfirmed = false;
    }

    public static Task<int> MarkNotificationsReadAsync(ApplicationDbContext database, string? accountId, DateTimeOffset through, CancellationToken token) =>
        database.Users.Where(user => user.Id == accountId && user.LockoutEnd != ApplicationUser.DisabledUntil &&
            (user.NotificationsReadThrough == null || user.NotificationsReadThrough < through))
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.NotificationsReadThrough, through), token);
}
