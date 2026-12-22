using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

public class MemberOverviewService(ApplicationDbContext database, ActivityPreviewClock clock)
{
    public async Task<MemberOverviewViewModel> GetAsync(ClaimsPrincipal account, CancellationToken cancellationToken)
    {
        var accountId = account.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = await database.UserProfiles.AsNoTracking()
            .Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => new { profile.UserId, profile.FullName, profile.IdentityUser.Email, profile.IdentityUser.PhoneNumber, profile.ProfileImage })
            .SingleOrDefaultAsync(cancellationToken);
        if (profile is null)
        {
            return new MemberOverviewViewModel("Member", account.Identity?.Name ?? "");
        }

        // Use the signed-in account's profile ID for every personal query.
        var hobbies = await (
            from saved in database.SavedHobbies
            join hobby in database.Hobbies on saved.HobbyId equals hobby.HobbyId
            join category in database.Categories on hobby.CategoryId equals category.CategoryId
            where saved.UserId == profile.UserId
            orderby saved.SavedAt descending
            select new MemberHobbyViewModel(hobby.Name, category.Name, hobby.IconKey, saved.SavedAt))
            .ToListAsync(cancellationToken);

        var now = clock.UtcNow;
        var enrollments = await (
            from enrollment in database.Enrollments
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            where enrollment.UserId == profile.UserId && enrollment.Status == "Confirmed"
            let endsAt = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                .Max(session => (DateTime?)session.EndsAt)
            orderby enrollment.CreatedAt descending
            select new MemberEnrollmentViewModel(activity.ActivityId, activity.Title,
                activity.ActivityType, activity.Delivery, enrollment.ConfirmedAt ?? enrollment.CreatedAt,
                endsAt, enrollment.BookedPriceFils, endsAt != null && endsAt <= now, activity.VenueAddress))
            .ToListAsync(cancellationToken);

        var goals = database.Goals.Where(goal => goal.UserId == profile.UserId);
        var recentGoals = await goals.OrderByDescending(goal => goal.CreatedAt).Take(5)
            .Select(goal => new MemberActivityViewModel("Goal created", goal.Title, goal.CreatedAt))
            .ToListAsync(cancellationToken);

        return new MemberOverviewViewModel(profile.FullName, profile.Email ?? "")
        {
            PhoneNumber = profile.PhoneNumber,
            HasProfilePhoto = !string.IsNullOrEmpty(profile.ProfileImage),
            Hobbies = hobbies,
            Enrollments = enrollments,
            CommunityCount = await database.CommunityMemberships.CountAsync(
                membership => membership.UserId == profile.UserId, cancellationToken),
            GoalCount = await goals.CountAsync(cancellationToken),
            RecentActivity = recentGoals
                .Concat(hobbies.Select(hobby => new MemberActivityViewModel("Hobby saved", hobby.Name, hobby.SavedAt)))
                .Concat(enrollments.Select(enrollment => new MemberActivityViewModel(
                    "Enrollment confirmed", enrollment.Title, enrollment.BookedAt)))
                .OrderByDescending(activity => activity.OccurredAt).Take(5).ToList()
        };
    }
}
