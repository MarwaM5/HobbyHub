using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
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
    private const string AdminRequest = "/admin/requests/";

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken token)
    {
        var snapshot = await ReadAsync(token);
        if (snapshot is null) return Forbid();
        var isMember = !User.IsInRole(AccountRoles.Admin) && !User.IsInRole(AccountRoles.Organizer);
        return View(isMember ? "Index" : "Workspace", snapshot);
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
        var back = "/Member/Dashboard";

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
            back = "/admin/dashboard";
            await AddAsync(from message in database.ContactMessages
                select new NotificationEntry { Id = message.MessageId, At = message.SubmittedAt,
                    Title = "New message", Detail = message.SubjectOrTopic == "General" ? message.SenderName : message.SubjectOrTopic, Url = "/admin/messages" });
            await AddAsync(from request in database.ActivityRequests
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                select new NotificationEntry { Id = request.RequestId, At = request.SubmittedAt,
                    Title = "New class or event request", Detail = activity.Title, Url = AdminRequest + request.RequestId });
            await AddAsync(from offer in database.ActivityOffers
                join request in database.ActivityRequests on offer.RequestId equals request.RequestId
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                where offer.ReplyChannel == "Portal" && offer.RepliedAt != null
                select new NotificationEntry { Id = offer.OfferId, At = offer.RepliedAt!.Value,
                    Title = offer.ReplyDecision == "Accepted" ? "Organizer accepted an offer" :
                        offer.ReplyDecision == "Declined" ? "Organizer declined an offer" : "Organizer asked for a change",
                    Detail = activity.Title, Url = AdminRequest + request.RequestId });
            await AddAsync(from payment in database.PaymentTransactions
                join invoice in database.Invoices on payment.InvoiceId equals invoice.InvoiceId
                join offer in database.ActivityOffers on invoice.OfferId equals offer.OfferId
                join request in database.ActivityRequests on offer.RequestId equals request.RequestId
                join activity in database.Activities on request.ActivityId equals activity.ActivityId
                where payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt != null && invoice.Status == "Paid"
                select new NotificationEntry { Id = payment.TransactionId, At = payment.ConfirmedAt!.Value,
                    Title = "Publishing fee paid",
                    Detail = activity.Title, Url = AdminRequest + request.RequestId });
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
                select new NotificationEntry { Id = offer.OfferId, At = offer.SentAt!.Value, Title = "New offer from HobbyHub",
                    Detail = row.activity.Title, Url = "/organizer/activities/" + row.request.RequestId });
            await AddAsync(from row in requests
                join update in database.OrganizerUpdates on row.request.RequestId equals update.RequestId
                // The new offer has its own notification, so a saved change does not need one.
                where update.OrganizerId == row.activity.OrganizerId && !update.Text.StartsWith(ActivityChanges.Mark)
                select new NotificationEntry { Id = update.UpdateId, At = update.CreatedAt,
                    Title = update.Kind == OrganizerUpdate.Closed ? "Your request was closed" : "New message from HobbyHub",
                    Detail = row.activity.Title, Url = "/organizer/activities/" + row.request.RequestId + "#updates" });
            await AddAsync(from update in database.OrganizerUpdates
                join organizer in database.Organizers on update.OrganizerId equals organizer.OrganizerId
                join message in database.ContactMessages on update.ContactMessageId equals message.MessageId
                where organizer.IdentityUserId == accountId && organizer.IsActive
                select new NotificationEntry { Id = update.UpdateId, At = update.CreatedAt, Title = "HobbyHub answered your message",
                    Detail = message.SubjectOrTopic == "General" ? "Contact page" : message.SubjectOrTopic,
                    Url = "/organizer/messages#update-" + update.UpdateId });
            // The newest offer reached its last day without a published activity.
            await AddAsync(from row in requests
                join offer in database.ActivityOffers on row.request.RequestId equals offer.RequestId
                where offer.SentAt != null && offer.ReplyDecision != "Declined" && offer.ReplyDecision != "ChangesRequested" &&
                    row.request.ReviewStatus != "Published" && !database.ActivityOffers.Any(later =>
                        later.RequestId == offer.RequestId && later.VersionNumber > offer.VersionNumber)
                select new NotificationEntry { Id = offer.OfferId, At = offer.PublishAt, Title = "Your offer expired",
                    Detail = row.activity.Title, Url = "/organizer/activities/" + row.request.RequestId });
            // The first session passed. An organizer who declined the offer already knows the activity stopped.
            await AddAsync(from row in requests
                where row.request.ReviewStatus != "Published" && !database.ActivityOffers.Any(offer =>
                    offer.RequestId == row.request.RequestId && offer.ReplyDecision == "Declined" &&
                    !database.ActivityOffers.Any(later => later.RequestId == offer.RequestId && later.VersionNumber > offer.VersionNumber))
                select new NotificationEntry { Id = row.request.RequestId,
                    At = database.ActivitySessions.Where(session => session.ActivityId == row.activity.ActivityId)
                        .Min(session => session.StartsAt),
                    // Requests closed before OrganizerUpdates existed have no saved closing time.
                    Title = row.request.ReviewStatus == "Declined" && !database.OrganizerUpdates.Any(update =>
                        update.RequestId == row.request.RequestId && update.Kind == OrganizerUpdate.Closed)
                        ? "Your request was closed" : "The dates passed before publishing",
                    Detail = row.activity.Title, Url = "/organizer/activities/" + row.request.RequestId });
            await AddAsync(from row in requests
                join offer in database.ActivityOffers on row.request.RequestId equals offer.RequestId
                join invoice in database.Invoices on offer.OfferId equals invoice.OfferId
                join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                where payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt != null && invoice.Status == "Paid"
                select new NotificationEntry { Id = payment.TransactionId, At = payment.ConfirmedAt!.Value,
                    Title = "Publishing fee received", Detail = row.activity.Title,
                    Url = "/organizer/invoices/" + row.request.RequestId });
            await AddAsync(from row in requests
                where row.activity.Status == "Published" && row.activity.PublishedAt != null
                select new NotificationEntry { Id = row.request.RequestId, At = row.activity.PublishedAt!.Value,
                    Title = "Your class or event is published", Detail = row.activity.Title,
                    Url = "/organizer/activities/" + row.request.RequestId });
            await AddAsync(from row in requests
                join enrollment in database.Enrollments on row.activity.ActivityId equals enrollment.ActivityId
                where enrollment.Status == "Confirmed" && enrollment.ConfirmedAt != null
                select new NotificationEntry { Id = enrollment.EnrollmentId, At = enrollment.ConfirmedAt!.Value,
                    Title = "New booking", Detail = row.activity.Title,
                    Url = "/organizer/activities/" + row.request.RequestId });
            await AddAsync(from payout in database.OrganizerPayouts
                join activity in owned on payout.ActivityId equals activity.ActivityId
                join payment in database.PaymentTransactions on payout.PayoutId equals payment.PayoutId
                where payout.Status == "Paid" && payment.Purpose == "OrganizerPayout" && payment.Status == "Succeeded" &&
                    payment.ConfirmedAt != null
                select new NotificationEntry { Id = payout.PayoutId, At = payout.CreatedAt,
                    Title = "HobbyHub paid you", Detail = activity.Title,
                    Url = "/organizer/statements/" + activity.ActivityId });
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
                    Title = "Booking confirmed", Detail = activity.Title, Url = "/Member/Profile#myEnrollments" });
            // Posts the member can still open: visible, in an active community they belong to.
            var openPosts = from post in database.CommunityPosts
                            join community in database.Communities on post.CommunityId equals community.CommunityId
                            where post.Status == "Visible" && community.Status == "Active" &&
                                community.Hobby.IsActive && community.Hobby.Category.IsActive &&
                                database.CommunityMemberships.Any(membership =>
                                    membership.CommunityId == community.CommunityId && membership.UserId == memberId)
                            select new { post.PostId, post.AuthorUserId, Hobby = community.Hobby.Name,
                                Url = "/Communities/Feed/" + community.Hobby.Slug + "#post-" + post.PostId };
            // A reply to the member's own post, or to a post where the member replied before.
            await AddAsync(from reply in database.CommunityPostReplies
                join post in openPosts on reply.PostId equals post.PostId
                join author in database.UserProfiles on reply.AuthorUserId equals author.UserId
                where reply.AuthorUserId != memberId && reply.Status == "Visible" &&
                    (post.AuthorUserId == memberId || database.CommunityPostReplies.Any(mine =>
                        mine.PostId == reply.PostId && mine.AuthorUserId == memberId && mine.Status == "Visible" &&
                        mine.ReplyId < reply.ReplyId))
                select new NotificationEntry { Id = reply.ReplyId, At = reply.CreatedAt,
                    Title = post.AuthorUserId == memberId ? "New reply to your post" : "New reply in a conversation you joined",
                    Detail = author.FullName + " · " + post.Hobby, Url = post.Url });
            await AddAsync(from reaction in database.PostReactions
                join post in openPosts on reaction.PostId equals post.PostId
                join person in database.UserProfiles on reaction.UserId equals person.UserId
                where post.AuthorUserId == memberId && reaction.UserId != memberId
                select new NotificationEntry { Id = reaction.PostId, At = reaction.CreatedAt,
                    Title = "New reaction to your post", Detail = person.FullName + " · " + post.Hobby, Url = post.Url });
            await AddAsync(from reaction in database.CommunityReplyReactions
                join reply in database.CommunityPostReplies on reaction.ReplyId equals reply.ReplyId
                join post in openPosts on reply.PostId equals post.PostId
                join person in database.UserProfiles on reaction.UserId equals person.UserId
                where reply.AuthorUserId == memberId && reply.Status == "Visible" && reaction.UserId != memberId
                select new NotificationEntry { Id = reaction.ReplyId, At = reaction.CreatedAt,
                    Title = "New reaction to your reply", Detail = person.FullName + " · " + post.Hobby, Url = post.Url });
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
