using Hobby_Hub.Services.Activities;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Catalog;

public class PublishedActivityReadService(ApplicationDbContext database, ActivityPreviewClock clock, TimeProvider timeProvider)
{
    public Task<List<FeaturedActivityViewModel>> GetFeaturedAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var reserved = ActivitySeats.Reserved(database.Enrollments, DateTime.UtcNow);
        return (from activity in ListedAt(now)
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            where activity.IsHomepageFeatured && hobby.IsActive && hobby.Category.IsActive &&
                database.Categories.Any(category => category.CategoryId == activity.CategoryId && category.IsActive)
            orderby activity.PublishAt descending, activity.ActivityId
            select new FeaturedActivityViewModel(activity.ActivityId, activity.Title, activity.ActivityType,
                activity.TicketPriceFils / 1000m, hobby.HomeImagePath,
                database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId && session.EndsAt > now)
                    .Min(session => (DateTime?)session.StartsAt),
                activity.Capacity - reserved.Count(enrollment => enrollment.ActivityId == activity.ActivityId)))
            .ToListAsync(cancellationToken);
    }

    public Task<List<ActivityCardViewModel>> GetBrowseAsync(bool signedIn, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var reserved = ActivitySeats.Reserved(database.Enrollments, DateTime.UtcNow);
        return (from activity in ListedAt(now)
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            join category in database.Categories on activity.CategoryId equals category.CategoryId
            where (signedIn || activity.IsHomepageFeatured) && hobby.IsActive && hobby.Category.IsActive && category.IsActive
            orderby activity.PublishAt descending, activity.ActivityId
            select new ActivityCardViewModel(activity.ActivityId, activity.Title, activity.ActivityType,
                activity.Description, hobby.Slug, hobby.Name, category.Slug, category.Name, activity.CoverImage,
                database.Organizers.Where(organizer => organizer.OrganizerId == activity.OrganizerId)
                    .Select(organizer => organizer.BusinessName).FirstOrDefault() ?? "HobbyHub",
                activity.Level, activity.Delivery, activity.TicketPriceFils / 1000m,
                activity.Capacity - reserved.Count(enrollment => enrollment.ActivityId == activity.ActivityId),
                database.ActivitySessions.Count(session => session.ActivityId == activity.ActivityId),
                database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId && session.EndsAt > now)
                    .Min(session => (DateTime?)session.StartsAt),
                activity.VenueAddress))
            .ToListAsync(cancellationToken);
    }

    public Task<ActivityDetailsViewModel?> GetDetailsAsync(int id, string? accountId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var reserved = ActivitySeats.Reserved(database.Enrollments, DateTime.UtcNow);
        return (from activity in database.Activities.AsNoTracking()
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            join category in database.Categories on activity.CategoryId equals category.CategoryId
            let enrolled = accountId != null && (from enrollment in database.Enrollments
                join profile in database.UserProfiles on enrollment.UserId equals profile.UserId
                where enrollment.ActivityId == activity.ActivityId && enrollment.Status == "Confirmed" &&
                    profile.IdentityUserId == accountId
                select enrollment.EnrollmentId).Any()
            where activity.ActivityId == id && activity.Status == "Published" &&
                (enrolled || activity.PublishAt <= now && now < activity.BookingClosesAt &&
                    (accountId != null || activity.IsHomepageFeatured) && hobby.IsActive && hobby.Category.IsActive && category.IsActive)
            select new ActivityDetailsViewModel(activity.ActivityId, activity.Title, activity.ActivityType,
                activity.TicketPriceFils / 1000m, activity.CoverImage, hobby.Slug, hobby.Name, category.Slug, category.Name,
                hobby.IconKey, database.Organizers.Where(organizer => organizer.OrganizerId == activity.OrganizerId)
                    .Select(organizer => organizer.BusinessName).FirstOrDefault() ?? "HobbyHub",
                activity.Level, activity.Delivery, activity.VenueAddress,
                activity.Description, activity.LearningOutcomes,
                activity.Capacity - reserved.Count(enrollment => enrollment.ActivityId == activity.ActivityId),
                database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .OrderBy(session => session.StartsAt)
                    .Select(session => new ActivitySessionViewModel(session.StartsAt, session.EndsAt)).ToList(), enrolled,
                // Everyone sees the place before booking. The Zoom details stay in GetOnlineSessionAsync.
                activity.VenueLatitude, activity.VenueLongitude))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OnlineSessionViewModel?> GetOnlineSessionAsync(int id, string accountId,
        CancellationToken cancellationToken)
    {
        // Meeting details belong to the confirmed participant, even when public bookings have closed.
        var session = await (from activity in database.Activities.AsNoTracking()
            join enrollment in database.Enrollments on activity.ActivityId equals enrollment.ActivityId
            join profile in database.UserProfiles on enrollment.UserId equals profile.UserId
            where activity.ActivityId == id && activity.Status == "Published" && activity.Delivery == "Online" &&
                profile.IdentityUserId == accountId && enrollment.Status == "Confirmed"
            select new OnlineSessionViewModel(activity.ActivityId, activity.Title, activity.ActivityType,
                database.Organizers.Where(organizer => organizer.OrganizerId == activity.OrganizerId)
                    .Select(organizer => organizer.BusinessName).FirstOrDefault() ?? "HobbyHub",
                activity.ZoomLink, activity.ZoomMeetingId, activity.ZoomPasscode,
                database.ActivitySessions.Where(item => item.ActivityId == activity.ActivityId)
                    .OrderBy(item => item.StartsAt)
                    .Select(item => new ActivitySessionViewModel(item.StartsAt, item.EndsAt)).ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        if (session is null) return null;

        // Use actual time for meeting access, independent of the catalog preview clock.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var active = session.Sessions.FirstOrDefault(item => item.StartsAt <= now && now < item.EndsAt);
        var next = session.Sessions.FirstOrDefault(item => item.StartsAt > now);
        if (active is not null && ActivitySubmissionRules.HasValidZoomDetails(session.ZoomUrl, session.ZoomMeetingId))
        {
            return session with
            {
                JoinState = "open",
                RefreshAfterMilliseconds = (long)Math.Ceiling((active.EndsAt - now).TotalMilliseconds)
            };
        }

        var refreshAt = active?.EndsAt ?? next?.StartsAt;
        return session with
        {
            JoinState = active is not null ? "missing" : next is not null ? "upcoming" :
                session.Sessions.Count == 0 ? "unscheduled" : "finished",
            NextSessionStartsAt = next?.StartsAt,
            RefreshAfterMilliseconds = refreshAt is { } boundary
                ? (long)Math.Ceiling((boundary - now).TotalMilliseconds) : null,
            ZoomUrl = null,
            ZoomMeetingId = null,
            ZoomPasscode = null
        };
    }

    private IQueryable<Activity> ListedAt(DateTime now)
        => database.Activities.AsNoTracking()
            .Where(activity => activity.Status == "Published" &&
                activity.PublishAt <= now && now < activity.BookingClosesAt);
}
