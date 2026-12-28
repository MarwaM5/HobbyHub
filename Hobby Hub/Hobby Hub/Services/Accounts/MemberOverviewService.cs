using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

public class MemberOverviewService(ApplicationDbContext database, ActivityPreviewClock clock,
    PublishedActivityReadService activities)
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
            select new MemberHobbyViewModel(hobby.Name, category.Name, hobby.IconKey, saved.SavedAt,
                hobby.Slug, category.Slug, category.IconKey, database.Communities.Any(community =>
                    community.HobbyId == hobby.HobbyId && community.Status == "Active" && hobby.IsActive && category.IsActive)))
            .ToListAsync(cancellationToken);

        var now = clock.UtcNow;
        var enrollments = await (
            from enrollment in database.Enrollments
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            where enrollment.UserId == profile.UserId && enrollment.Status == "Confirmed"
            let endsAt = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                .Max(session => (DateTime?)session.EndsAt)
            // The session the member goes to next: the first one that has not ended yet.
            let nextStartsAt = database.ActivitySessions
                .Where(session => session.ActivityId == activity.ActivityId && session.EndsAt > now)
                .Min(session => (DateTime?)session.StartsAt)
            orderby enrollment.CreatedAt descending
            select new MemberEnrollmentViewModel(activity.ActivityId, activity.Title,
                activity.ActivityType, activity.Delivery, enrollment.ConfirmedAt ?? enrollment.CreatedAt,
                endsAt, enrollment.BookedPriceFils, endsAt != null && endsAt <= now, activity.VenueAddress,
                activity.VenueLatitude, activity.VenueLongitude,
                nextStartsAt, activity.CoverImage ?? hobby.HomeImagePath, enrollment.EnrollmentId, hobby.Slug))
            .ToListAsync(cancellationToken);

        var goals = database.Goals.Where(goal => goal.UserId == profile.UserId);
        var goalList = await goals.OrderByDescending(goal => goal.CreatedAt)
            .Select(goal => new MemberGoalViewModel(goal.GoalId,
                database.Hobbies.Where(hobby => hobby.HobbyId == goal.HobbyId).Select(hobby => hobby.Slug).FirstOrDefault() ?? "",
                goal.Title,
                database.GoalMilestones.Count(step => step.GoalId == goal.GoalId),
                database.GoalMilestones.Count(step => step.GoalId == goal.GoalId && step.IsCompleted),
                database.GoalMilestones.Where(step => step.GoalId == goal.GoalId && !step.IsCompleted)
                    .OrderBy(step => step.SortOrder).Select(step => step.Title).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        // The newest posts of other people in the communities this member joined.
        var communityPosts = await (
            from post in database.CommunityPosts
            join community in database.Communities on post.CommunityId equals community.CommunityId
            join author in database.UserProfiles on post.AuthorUserId equals author.UserId
            where post.Status == "Visible" && post.AuthorUserId != profile.UserId &&
                community.Status == "Active" && community.Hobby.IsActive && community.Hobby.Category.IsActive &&
                database.CommunityMemberships.Any(membership =>
                    membership.CommunityId == community.CommunityId && membership.UserId == profile.UserId)
            orderby post.CreatedAt descending
            select new MemberCommunityPostViewModel(post.PostId, author.FullName, community.Hobby.Name, community.Hobby.Slug,
                post.Body, database.CommunityPostReplies.Count(reply => reply.PostId == post.PostId && reply.Status == "Visible"),
                post.CreatedAt))
            .Take(3).ToListAsync(cancellationToken);

        // The same list as the Classes page, without the ones that are full.
        var published = await activities.GetBrowseAsync(true, cancellationToken);

        return new MemberOverviewViewModel(profile.FullName, profile.Email ?? "")
        {
            PhoneNumber = profile.PhoneNumber,
            HasProfilePhoto = !string.IsNullOrEmpty(profile.ProfileImage),
            Hobbies = hobbies,
            Enrollments = enrollments,
            CommunityCount = await database.CommunityMemberships.CountAsync(
                membership => membership.UserId == profile.UserId, cancellationToken),
            GoalCount = goalList.Count,
            Goals = goalList,
            OpenActivities = published.Where(activity => activity.Seats > 0).ToList(),
            CommunityPosts = communityPosts
        };
    }
}
