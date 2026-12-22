using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.Admin + "," + AccountRoles.Organizer + "," + AccountRoles.User)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("notifications")]
public class NotificationsController(ApplicationDbContext database) : Controller
{
    private const int PageSize = 30;
    private const string AdminInbox = "/admin/dashboard/dashboard.html?tab=inbox";

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var snapshot = await ReadAsync(token);
        return snapshot is null ? Forbid() : View(snapshot);
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count(CancellationToken token)
    {
        var snapshot = await ReadAsync(token, countOnly: true);
        return snapshot is null ? Forbid() : Json(new { unread = snapshot.Unread });
    }

    [HttpPost("read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(DateTimeOffset through, CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var now = DateTimeOffset.UtcNow;
        if (!ModelState.IsValid || through == default || through > now) return BadRequest();

        await database.Users.Where(user => user.Id == accountId && user.LockoutEnd != ApplicationUser.DisabledUntil &&
            (user.NotificationsReadThrough == null || user.NotificationsReadThrough < through))
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.NotificationsReadThrough, through), token);
        return RedirectToAction(nameof(Index));
    }

    private async Task<NotificationFeed?> ReadAsync(CancellationToken token, bool countOnly = false)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var account = await database.Users.AsNoTracking().Where(user => user.Id == accountId)
            .Select(user => new { user.NotificationsReadThrough, user.LockoutEnd }).SingleOrDefaultAsync(token);
        if (account is null || account.LockoutEnd == ApplicationUser.DisabledUntil) return null;
        var now = DateTime.UtcNow;
        var since = now.AddDays(-30);
        var entries = new List<NotificationEntry>();
        var readThrough = account.NotificationsReadThrough?.UtcDateTime;
        var unread = 0;
        var back = "/pages/dashboard/dashboard.html";

        async Task AddAsync(IQueryable<NotificationEntry> source)
        {
            var recent = source.Where(entry => entry.At >= since && entry.At <= now);
            if (countOnly)
            {
                if (unread <= PageSize)
                    unread += await recent.Where(entry => readThrough == null || entry.At > readThrough)
                        .Select(entry => entry.Id).Take(PageSize + 1 - unread).CountAsync(token);
                return;
            }

            entries.AddRange(await recent.OrderByDescending(entry => entry.At).ThenByDescending(entry => entry.Id)
                .Take(PageSize + 1).ToListAsync(token));
        }

        if (User.IsInRole(AccountRoles.Admin))
        {
            back = "/admin/dashboard/dashboard.html";
            await AddAsync(from message in database.ContactMessages
                select new NotificationEntry { Id = message.MessageId, At = message.SubmittedAt,
                    Title = "New contact message", Detail = message.SubjectOrTopic, Url = AdminInbox + "#generalMessages" });
            await AddAsync(from request in database.ActivityRequests
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                select new NotificationEntry { Id = request.RequestId, At = request.SubmittedAt,
                    Title = "New activity request", Detail = activity.Title, Url = AdminInbox + "&request=" + request.RequestId });
            await AddAsync(from offer in database.ActivityOffers
                join request in database.ActivityRequests on offer.RequestId equals request.RequestId
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                where offer.ReplyChannel == "Portal" && offer.RepliedAt != null
                select new NotificationEntry { Id = offer.OfferId, At = offer.RepliedAt!.Value,
                    Title = offer.ReplyDecision == "Accepted" ? "Organizer accepted an offer" :
                        offer.ReplyDecision == "Declined" ? "Organizer declined an offer" : "Organizer requested changes",
                    Detail = activity.Title, Url = AdminInbox + "&request=" + request.RequestId });
            await AddAsync(from payment in database.PaymentTransactions
                join invoice in database.Invoices on payment.InvoiceId equals invoice.InvoiceId
                join offer in database.ActivityOffers on invoice.OfferId equals offer.OfferId
                join request in database.ActivityRequests on offer.RequestId equals request.RequestId
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                where payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt != null && invoice.Status == "Paid"
                select new NotificationEntry { Id = payment.TransactionId, At = payment.ConfirmedAt!.Value,
                    Title = payment.ExecutionMode == "Demo" ? "CliQ Sandbox publication payment recorded" : "Publication fees paid",
                    Detail = activity.Title, Url = AdminInbox + "&request=" + request.RequestId });
        }
        else if (User.IsInRole(AccountRoles.Organizer))
        {
            back = "/organizer";
            var owned = from activity in database.Activities
                        join organizer in database.Organizers on activity.OrganizerId equals organizer.OrganizerId
                        where organizer.IdentityUserId == accountId && organizer.IsActive
                        select activity;
            var requests = from activity in owned
                           join request in database.ActivityRequests on activity.ActivityId equals request.ActivityId
                           select new { activity, request };
            await AddAsync(from row in requests
                join offer in database.ActivityOffers on row.request.RequestId equals offer.RequestId
                where offer.SentAt != null && !database.ActivityOffers.Any(later =>
                    later.RequestId == offer.RequestId && later.VersionNumber > offer.VersionNumber && later.SentAt != null)
                select new NotificationEntry { Id = offer.OfferId, At = offer.SentAt!.Value, Title = "New publication offer",
                    Detail = row.activity.Title, Url = "/organizer/requests/" + row.request.RequestId });
            await AddAsync(from row in requests
                where row.activity.Status == "Published" && row.activity.PublishedAt != null
                select new NotificationEntry { Id = row.request.RequestId, At = row.activity.PublishedAt!.Value,
                    Title = "Activity approved for publication", Detail = row.activity.Title,
                    Url = "/organizer/requests/" + row.request.RequestId });
            await AddAsync(from row in requests
                join enrollment in database.Enrollments on row.activity.ActivityId equals enrollment.ActivityId
                where enrollment.Status == "Confirmed" && enrollment.ConfirmedAt != null
                select new NotificationEntry { Id = enrollment.EnrollmentId, At = enrollment.ConfirmedAt!.Value,
                    Title = "New confirmed registration", Detail = row.activity.Title,
                    Url = "/organizer/requests/" + row.request.RequestId });
            await AddAsync(from payout in database.OrganizerPayouts
                join activity in owned on payout.ActivityId equals activity.ActivityId
                join payment in database.PaymentTransactions on payout.PayoutId equals payment.PayoutId
                where payout.Status == "Paid" && payment.Purpose == "OrganizerPayout" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt != null
                select new NotificationEntry { Id = payout.PayoutId, At = payout.CreatedAt,
                    Title = payment.ExecutionMode == "Demo" ? "Sandbox payout receipt available" : "Payout receipt available",
                    Detail = activity.Title, Url = "/organizer/payments#booking-proceeds" });
        }
        else
        {
            var memberId = await database.UserProfiles.Where(user => user.IdentityUserId == accountId)
                .Select(user => (int?)user.UserId).SingleOrDefaultAsync(token);
            if (memberId is null) return null;
            await AddAsync(from enrollment in database.Enrollments
                join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
                where enrollment.UserId == memberId && enrollment.Status == "Confirmed" && enrollment.ConfirmedAt != null
                select new NotificationEntry { Id = enrollment.EnrollmentId, At = enrollment.ConfirmedAt!.Value,
                    Title = "Booking confirmed", Detail = activity.Title, Url = "/pages/profile/profile.html#myEnrollments" });
            await AddAsync(from reply in database.CommunityPostReplies
                join post in database.CommunityPosts on reply.PostId equals post.PostId
                join community in database.Communities on post.CommunityId equals community.CommunityId
                where post.AuthorUserId == memberId && reply.AuthorUserId != memberId &&
                    reply.Status == "Visible" && post.Status == "Visible" && community.Status == "Active" &&
                    community.Hobby.IsActive && community.Hobby.Category.IsActive &&
                    database.CommunityMemberships.Any(membership => membership.CommunityId == community.CommunityId &&
                        membership.UserId == memberId)
                select new NotificationEntry { Id = reply.ReplyId, At = reply.CreatedAt, Title = "New reply to your post",
                    Detail = community.Hobby.Name, Url = "/pages/community/communityFeed/communityFeed.html?id=" + community.Hobby.Slug + "#post-" + post.PostId });
        }

        if (!countOnly) unread = entries.Count(entry => readThrough is null || entry.At > readThrough);
        return new NotificationFeed(entries.OrderByDescending(entry => entry.At).ThenByDescending(entry => entry.Id)
            .Take(PageSize).ToArray(), readThrough, new DateTimeOffset(now), Math.Min(unread, PageSize + 1), back);
    }
}

public sealed record NotificationFeed(IReadOnlyList<NotificationEntry> Entries, DateTime? ReadThrough,
    DateTimeOffset Through, int Unread, string Back);

public sealed class NotificationEntry
{
    public int Id { get; init; }
    public DateTime At { get; init; }
    public string Title { get; init; } = "";
    public string Detail { get; init; } = "";
    public string Url { get; init; } = "";
}
