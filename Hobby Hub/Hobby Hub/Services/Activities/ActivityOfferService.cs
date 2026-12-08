using System.Data;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Email;
using Hobby_Hub.Services.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public class ActivityOfferService(ApplicationDbContext database, SmtpEmailSender email)
{
    public static long FeeForPeriod(DateTime start, DateTime end, long dailyRate) =>
        (long)Math.Round((decimal)(end - start).Ticks * dailyRate / TimeSpan.TicksPerDay, MidpointRounding.AwayFromZero);

    public static bool HasExpired(DateTime publicationStartsAt, DateTime utcNow) => publicationStartsAt <= utcNow;

    internal const string ExpiredOffer = "This offer expired when its proposed listing start passed. Review the dates before preparing a new offer.";
    internal const string ExpiredPaidOffer = "Publication fees were already recorded. Review the existing receipt before changing this expired offer.";

    public async Task<string?> PrepareAsync(int id, string? accountId, ActivityOfferForm form, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await database.ActivityRequests.FindAsync([id], token);
        if (request is null) return "This request is no longer available.";
        var latest = await LatestAsync(id, token);
        if ((latest?.OfferId ?? 0) != form.OfferId) return StaleOffer;
        if (request.ReviewStatus is not ("Review" or "AwaitingReply" or "ChangesRequested" or "Declined"))
            return "This request already has an accepted offer.";

        var adminId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (adminId is null) return "The signed-in administrator profile is unavailable.";

        var activity = await database.Activities.SingleAsync(item => item.ActivityId == request.ActivityId, token);
        if (HasExpired(activity.PublishAt, DateTime.UtcNow))
            return "Set a future listing start before preparing the offer.";
        if (form.Method is not null and not "cliq") return "Use CliQ for new receiving details.";
        var method = ActivitySubmissionRules.PayoutMethod(form.Method);
        if (form.Method is not null)
        {
            var error = ActivitySubmissionRules.ValidateReceivingDetails(form.AccountName, form.Provider,
                form.Method, form.AccountNumber);
            if (error is not null) return error;
        }
        if (request.ReviewStatus == "AwaitingReply" && form.Method is null)
            return "Update the receiving details or record the organizer’s reply.";

        var rates = await SiteSettingsService.ReadRatesAsync(database, token);
        var savedPricing = request.ReviewStatus == "AwaitingReply" ? latest : null;
        var configuredAccount = await database.PlatformSettings.AsNoTracking().SingleOrDefaultAsync(token);

        var offer = new ActivityOffer
        {
            RequestId = id, VersionNumber = (latest?.VersionNumber ?? 0) + 1,
            PreparedByUserId = adminId.Value, PreparedAt = DateTime.UtcNow,
            PublishAt = activity.PublishAt, BookingClosesAt = activity.BookingClosesAt,
            IsHomepageFeatured = activity.IsHomepageFeatured, TicketPriceFils = activity.TicketPriceFils,
            CommissionPercent = activity.CommissionPercent,
            ListingFeeFils = savedPricing?.ListingFeeFils ?? (activity.TicketPriceFils == 0
                ? FeeForPeriod(activity.PublishAt, activity.BookingClosesAt, rates.FreeListingDailyFils) : 0),
            HomepageFeeFils = savedPricing?.HomepageFeeFils ?? (activity.IsHomepageFeatured
                ? FeeForPeriod(activity.PublishAt, activity.BookingClosesAt, rates.HomepageDailyFils) : 0),
            ReceivingAccountName = form.AccountName?.Trim() ?? latest?.ReceivingAccountName ?? configuredAccount?.ReceivingAccountName,
            ReceivingMethod = method ?? latest?.ReceivingMethod ?? configuredAccount?.ReceivingMethod,
            ReceivingProvider = form.Provider?.Trim() ?? latest?.ReceivingProvider ?? configuredAccount?.ReceivingProvider,
            ReceivingAccountNumber = form.AccountNumber?.Trim() ?? latest?.ReceivingAccountNumber ?? configuredAccount?.ReceivingAccountNumber
        };
        database.ActivityOffers.Add(offer);
        request.ReviewStatus = "AwaitingReply";
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> ReplyAsync(int id, ActivityOfferReplyForm form, CancellationToken token)
    {
        if (!form.Confirmed || form.Decision is not ("Accepted" or "ChangesRequested" or "Declined") ||
            form.Channel is not ("email" or "phone" or "whatsapp") || string.IsNullOrWhiteSpace(form.Reference))
            return "Confirm the organizer’s actual reply and enter its channel and dated reference.";

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await database.ActivityRequests.FindAsync([id], token);
        if (request is null) return "This request is no longer available.";
        var offer = await LatestAsync(id, token);
        if (request.ReviewStatus != "AwaitingReply" || offer is null || offer.OfferId != form.OfferId || offer.ReplyDecision is not null)
            return StaleOffer;
        var recordedAt = DateTime.UtcNow;
        if (form.Decision == "Accepted" && HasExpired(offer.PublishAt, recordedAt))
            return ExpiredOffer;
        var feeDue = offer.ListingFeeFils + offer.HomepageFeeFils > 0;
        if (form.Decision == "Accepted" && feeDue && offer.ReceivingMethod is null)
            return "Save HobbyHub’s receiving details and share the updated offer before recording acceptance.";

        // At this point the admin confirms the offer was sent and the reply was received.
        offer.SentAt ??= recordedAt;
        offer.RepliedAt = recordedAt;
        offer.ReplyDecision = form.Decision;
        offer.ReplyChannel = ActivitySubmissionRules.ContactMethod(form.Channel);
        offer.ReplyReference = form.Reference.Trim();
        request.ReviewStatus = form.Decision == "Accepted" ? (feeDue ? "AwaitingFees" : "ReadyToPublish") : form.Decision;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public async Task<string?> SendEmailAsync(int id, int offerId, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        // Keep the current request and version stable until SMTP accepts the message.
        var request = await database.ActivityRequests
            .FromSqlInterpolated($"SELECT * FROM dbo.ActivityRequests WITH (ROWLOCK, XLOCK) WHERE RequestId = {id}")
            .SingleOrDefaultAsync(token);
        if (request?.ReviewStatus != "AwaitingReply") return StaleOffer;
        if (request.PreferredContact != "Email") return "The organizer chose a different contact method.";

        var offer = await LatestAsync(id, token);
        if (offer is null || offer.OfferId != offerId || offer.ReplyDecision is not null) return StaleOffer;
        if (HasExpired(offer.PublishAt, DateTime.UtcNow)) return ExpiredOffer;
        if (offer.SentAt.HasValue) return null;

        var fees = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (fees > 0 && offer.ReceivingMethod is null)
            return "Save HobbyHub’s receiving details before sharing this offer.";

        var title = await database.Activities.Where(activity => activity.ActivityId == request.ActivityId)
            .Select(activity => activity.Title).SingleAsync(token);
        var message = ActivityOfferEmailTemplate.Render(request, offer, title);
        var sent = await email.SendAsync(request.SubmitterEmail, $"HobbyHub activity offer · Version {offer.VersionNumber}",
            message.PlainText, token, message.Html);
        if (!sent) return "The offer email could not be sent. Check email delivery and try again.";

        // Record a confirmed SMTP submission even if the browser closes immediately afterward.
        offer.SentAt = DateTime.UtcNow;
        await database.SaveChangesAsync(CancellationToken.None);
        await transaction.CommitAsync(CancellationToken.None);
        return null;
    }

    public async Task<string?> EditAsync(int id, ActivityProposalEditForm form, CancellationToken token)
    {
        if (form.PriceJod is null or < 0 or > long.MaxValue / 1000m || decimal.Round(form.PriceJod.Value, 3) != form.PriceJod ||
            form.PublishAt.Year < 2000 || form.BookingClosesAt.Year < 2000)
            return "Check the ticket price and publication dates.";
        var start = ActivitySubmissionRules.ToUtc(form.PublishAt);
        var deadline = ActivitySubmissionRules.ToUtc(form.BookingClosesAt);

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await database.ActivityRequests.FindAsync([id], token);
        if (request is null) return "This request is no longer available.";
        var latest = await LatestAsync(id, token);
        if ((latest?.OfferId ?? 0) != form.OfferId) return StaleOffer;
        var now = DateTime.UtcNow;
        var expiredAcceptedOffer = (request.ReviewStatus is "AwaitingFees" or "ReadyToPublish") &&
            latest is not null && HasExpired(latest.PublishAt, now);
        if (!expiredAcceptedOffer && request.ReviewStatus is not ("Review" or "ChangesRequested" or "Declined" or "AwaitingReply"))
            return "This request already has an accepted offer.";
        if (expiredAcceptedOffer && await database.Invoices.AnyAsync(
                invoice => invoice.OfferId == form.OfferId && invoice.Status == "Paid", token))
            return ExpiredPaidOffer;

        var activity = await database.Activities.SingleAsync(item => item.ActivityId == request.ActivityId, token);
        var firstSession = await database.ActivitySessions.Where(item => item.ActivityId == activity.ActivityId)
            .MinAsync(item => (DateTime?)item.StartsAt, token);
        if (firstSession is null || HasExpired(start, now) || start >= deadline || deadline > firstSession)
            return "Set a future listing start and a booking deadline after it, at or before the first session.";

        activity.Title = form.Title.Trim();
        activity.Description = form.Description.Trim();
        activity.Capacity = form.Capacity;
        activity.PublishAt = start;
        activity.BookingClosesAt = deadline;
        var wasPaid = activity.TicketPriceFils > 0;
        activity.TicketPriceFils = (long)(form.PriceJod!.Value * 1000);
        if (activity.TicketPriceFils == 0) activity.CommissionPercent = 0;
        else if (!wasPaid)
            activity.CommissionPercent = (await SiteSettingsService.ReadRatesAsync(database, token)).DefaultCommissionPercent;
        activity.IsHomepageFeatured = form.IsHomepageFeatured;
        request.ReviewStatus = "Review";
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    private Task<ActivityOffer?> LatestAsync(int id, CancellationToken token) =>
        database.ActivityOffers.Where(offer => offer.RequestId == id)
            .OrderByDescending(offer => offer.VersionNumber).FirstOrDefaultAsync(token);

    private const string StaleOffer = "The offer has changed or the reply was already recorded. Reopen the request to continue.";
}
