using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Reads the activities of one organizer, or of everyone when organizerId is null (administrator).
public class WorkspaceActivityService(ApplicationDbContext database)
{
    public Task<List<WorkspaceActivityRow>> ReadAsync(int? organizerId, CancellationToken token) =>
        (from request in database.ActivityRequests.AsNoTracking()
         join activity in database.Activities on request.ActivityId equals activity.ActivityId
         join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
         where organizerId == null || activity.OrganizerId == organizerId
         let offer = database.ActivityOffers.Where(item => item.RequestId == request.RequestId)
             .OrderByDescending(item => item.VersionNumber).FirstOrDefault()
         orderby request.SubmittedAt descending
         select new WorkspaceActivityRow(request.RequestId, activity.ActivityId, activity.Title, request.SubmittedBusinessName,
             hobby.Slug, request.ReviewStatus, offer != null && offer.SentAt != null,
             offer != null ? (DateTime?)offer.PublishAt : null,
             offer != null ? offer.ListingFeeFils + offer.HomepageFeeFils : 0,
             activity.Capacity, database.Enrollments.Count(enrollment =>
                 enrollment.ActivityId == activity.ActivityId && enrollment.Status == "Confirmed"),
             activity.TicketPriceFils, database.ActivitySessions
                 .Where(session => session.ActivityId == activity.ActivityId).Min(session => (DateTime?)session.StartsAt),
             database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                 .Max(session => (DateTime?)session.EndsAt), request.SubmittedAt,
             offer != null && offer.ReplyDecision == "Declined" && !database.OrganizerUpdates.Any(update =>
                 update.RequestId == request.RequestId && update.Kind == OrganizerUpdate.Closed), activity.ActivityType))
            .ToListAsync(token);
}
