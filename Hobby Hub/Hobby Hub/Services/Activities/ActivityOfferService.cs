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

    internal const string ExpiredOffer = "This offer expired because its publishing date passed. Choose new dates first.";
    internal const string ExpiredPaidOffer = "The publishing fee is already paid. Agree with the organizer before you change this offer.";

    public async Task<string?> PrepareAsync(int id, string? accountId, ActivityOfferForm form, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await LockRequestAsync(id, token);
        if (request is null) return "This request is no longer available.";
        var latest = await LatestAsync(id, token);
        if ((latest?.OfferId ?? 0) != form.OfferId) return StaleOffer;
        if (request.ReviewStatus is not ("Review" or "AwaitingReply" or "ChangesRequested" or "Declined"))
            return "The organizer already accepted an offer for this request.";

        var adminId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (adminId is null) return "Your administrator account was not found. Log in again.";

        var activity = await database.Activities.SingleAsync(item => item.ActivityId == request.ActivityId, token);
        if (HasExpired(activity.PublishAt, DateTime.UtcNow))
            return "Set a future listing start before preparing the offer.";
        if (form.Method is not null and not "cliq") return "Use a CliQ account.";
        var method = ActivitySubmissionRules.PayoutMethod(form.Method);
        var iban = ActivitySubmissionRules.JordanianIban(form.AccountNumber);
        if (form.Method is not null)
        {
            var portal = await database.Organizers.AnyAsync(owner => owner.OrganizerId == activity.OrganizerId &&
                owner.IdentityUserId != null, token);
            if (portal && iban is null) return "Enter HobbyHub’s Jordanian IBAN for this offer.";
            if (portal && iban == ActivitySubmissionRules.JordanianIban(request.PayoutAccountNumber))
                return "Enter HobbyHub’s IBAN, not the organizer’s.";
            var error = ActivitySubmissionRules.ValidateReceivingDetails(form.AccountName, form.Provider,
                form.Method, iban ?? form.AccountNumber);
            if (error is not null) return error;
        }
        if (request.ReviewStatus == "AwaitingReply" && form.Method is null)
            return "Change the account details or save the organizer’s answer.";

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
            ReceivingAccountNumber = iban ?? form.AccountNumber?.Trim() ?? latest?.ReceivingAccountNumber ?? configuredAccount?.ReceivingAccountNumber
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
            return "Confirm the organizer’s answer, and write how and when it arrived.";

        return await RecordReplyAsync(id, form.OfferId, form.Decision,
            ActivitySubmissionRules.ContactMethod(form.Channel), form.Reference.Trim(), null, token);
    }

    public Task<string?> ReplyFromPortalAsync(int id, int offerId, string decision, string? notes,
        int organizerId, CancellationToken token)
    {
        notes = notes?.Trim();
        if (decision is not ("Accepted" or "ChangesRequested" or "Declined") || notes?.Length > 300 ||
            (decision == "ChangesRequested" && string.IsNullOrEmpty(notes)))
            return Task.FromResult<string?>("Choose an answer, and write what to change in up to 300 characters.");

        return RecordReplyAsync(id, offerId, decision, "Portal", notes ?? "", organizerId, token);
    }

    private async Task<string?> RecordReplyAsync(int id, int offerId, string decision, string? channel,
        string reference, int? organizerId, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var request = await LockRequestAsync(id, token);
        if (request is null) return "This request is no longer available.";
        var organizer = await (from activity in database.Activities
            join owner in database.Organizers on activity.OrganizerId equals owner.OrganizerId
            where activity.ActivityId == request.ActivityId
            select owner).SingleOrDefaultAsync(token);
        if (organizerId is not null && (organizer?.OrganizerId != organizerId || organizer?.IsActive != true))
            return "This request is no longer available.";
        if (organizerId is null && organizer?.IdentityUserId is not null)
            return "The organizer answers from their HobbyHub account.";

        var offer = await LatestAsync(id, token);
        if (request.ReviewStatus != "AwaitingReply" || offer is null || offer.OfferId != offerId ||
            offer.ReplyDecision is not null || (organizerId is not null && offer.SentAt is null))
            return StaleOffer;
        var recordedAt = DateTime.UtcNow;
        if ((organizerId is not null || decision == "Accepted") && HasExpired(offer.PublishAt, recordedAt))
            return ExpiredOffer;
        var feeDue = offer.ListingFeeFils + offer.HomepageFeeFils > 0;
        if (decision == "Accepted" && feeDue && offer.ReceivingMethod is null)
            return "Save HobbyHub’s account details and send the new offer first.";

        offer.SentAt ??= recordedAt;
        offer.RepliedAt = recordedAt;
        offer.ReplyDecision = decision;
        offer.ReplyChannel = channel;
        offer.ReplyReference = reference;
        request.ReviewStatus = decision == "Accepted" ? (feeDue ? "AwaitingFees" : "ReadyToPublish") : decision;
        if (decision == "Accepted" && feeDue && organizerId is not null)
            database.Invoices.Add(ActivityPublicationService.CreateInvoice(offer));
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    public Task<string?> SendEmailAsync(int id, int offerId, CancellationToken token) =>
        SendAsync(id, offerId, viaPortal: false, token);

    public Task<string?> SendToPortalAsync(int id, int offerId, CancellationToken token) =>
        SendAsync(id, offerId, viaPortal: true, token);

    private async Task<string?> SendAsync(int id, int offerId, bool viaPortal, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        // Keep the current request and version stable until SMTP accepts the message.
        var request = await LockRequestAsync(id, token);
        if (request?.ReviewStatus != "AwaitingReply") return StaleOffer;
        var linked = await database.Activities.AnyAsync(activity => activity.ActivityId == request.ActivityId &&
            database.Organizers.Any(owner => owner.OrganizerId == activity.OrganizerId &&
                owner.IdentityUserId != null && (!viaPortal || owner.IsActive)), token);
        if (linked != viaPortal) return linked ? "Send this offer to the organizer’s account."
            : "This organizer has no HobbyHub account.";
        if (!viaPortal && request.PreferredContact != "Email") return "The organizer asked to be contacted in another way.";

        var offer = await LatestAsync(id, token);
        if (offer is null || offer.OfferId != offerId || offer.ReplyDecision is not null) return StaleOffer;
        if (HasExpired(offer.PublishAt, DateTime.UtcNow)) return ExpiredOffer;
        if (offer.SentAt.HasValue) return null;

        var fees = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (fees > 0 && offer.ReceivingMethod is null)
            return "Save HobbyHub’s account details before you send this offer.";

        if (viaPortal)
        {
            offer.SentAt = DateTime.UtcNow;
            await database.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return null;
        }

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
            return "Check the ticket price and the dates.";
        var start = ActivitySubmissionRules.ToUtc(form.PublishAt);
        var deadline = ActivitySubmissionRules.ToUtc(form.BookingClosesAt);

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await LockRequestAsync(id, token);
        if (request is null) return "This request is no longer available.";
        var latest = await LatestAsync(id, token);
        if ((latest?.OfferId ?? 0) != form.OfferId) return StaleOffer;
        var now = DateTime.UtcNow;
        var expiredAcceptedOffer = (request.ReviewStatus is "AwaitingFees" or "ReadyToPublish") &&
            latest is not null && HasExpired(latest.PublishAt, now);
        if (!expiredAcceptedOffer && request.ReviewStatus is not ("Review" or "ChangesRequested" or "Declined" or "AwaitingReply"))
            return "The organizer already accepted an offer for this request.";
        var invoice = expiredAcceptedOffer
            ? await database.Invoices.SingleOrDefaultAsync(item => item.OfferId == form.OfferId, token)
            : null;
        if (invoice?.Status == "Paid") return ExpiredPaidOffer;
        if (invoice is not null && await HasOpenPaymentAsync(invoice.InvoiceId, token))
            return "A payment for this offer is not finished. Close it first.";

        var activity = await database.Activities.SingleAsync(item => item.ActivityId == request.ActivityId, token);
        var firstSession = await database.ActivitySessions.Where(item => item.ActivityId == activity.ActivityId)
            .MinAsync(item => (DateTime?)item.StartsAt, token);
        if (firstSession is null || HasExpired(start, now) || start >= deadline || deadline > firstSession)
            return "Set a future listing start and a booking deadline after it, at or before the first session.";

        if (invoice?.Status == "Issued") invoice.Status = "Void";
        var before = ActivityChanges.Read(activity);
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
        // An organizer with an account sees every change next to the new offer.
        var changes = ActivityChanges.Compare(before, ActivityChanges.Read(activity));
        if (changes.Count > 0 && await database.Organizers.AnyAsync(owner => owner.OrganizerId == activity.OrganizerId &&
                owner.IdentityUserId != null, token))
            database.OrganizerUpdates.Add(new OrganizerUpdate
            {
                OrganizerId = activity.OrganizerId!.Value, RequestId = id, Kind = OrganizerUpdate.Message,
                Text = ActivityChanges.ToText(changes), SubmissionId = Guid.NewGuid(), CreatedAt = now
            });
        request.ReviewStatus = "Review";
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    // Closes a request whose first session has passed, and saves when and why for the organizer. A paid request stays open, because its money needs a decision.
    public async Task<string?> CloseAsync(int id, int offerId, string text, Guid submissionId, CancellationToken token)
    {
        if (submissionId == Guid.Empty) return "Refresh the page and try again.";
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var request = await LockRequestAsync(id, token);
        if (request is null) return "This request is no longer available.";
        if (request.ReviewStatus is "Published" or "Declined") return "This request is already finished.";
        var latest = await LatestAsync(id, token);
        if ((latest?.OfferId ?? 0) != offerId) return StaleOffer;

        var firstSession = await database.ActivitySessions.Where(item => item.ActivityId == request.ActivityId)
            .MinAsync(item => (DateTime?)item.StartsAt, token);
        if (firstSession is null) return "This request has no sessions, so it can’t be closed. Write to the organizer instead.";
        if (firstSession > DateTime.UtcNow) return "The first session hasn’t started. Choose new dates instead.";

        var invoice = await database.Invoices.SingleOrDefaultAsync(item => item.OfferId == offerId, token);
        if (invoice?.Status == "Paid") return ExpiredPaidOffer;
        if (invoice is not null && await HasOpenPaymentAsync(invoice.InvoiceId, token))
            return "A payment for this offer is not finished. Close it first.";

        if (invoice?.Status == "Issued") invoice.Status = "Void";
        request.ReviewStatus = "Declined";
        var organizerId = await database.Activities.Where(activity => activity.ActivityId == request.ActivityId)
            .Select(activity => activity.OrganizerId).SingleAsync(token);
        if (organizerId is not null)
            database.OrganizerUpdates.Add(new OrganizerUpdate
            {
                OrganizerId = organizerId.Value, RequestId = id, Kind = OrganizerUpdate.Closed,
                Text = text, SubmissionId = submissionId, CreatedAt = DateTime.UtcNow
            });
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    private Task<bool> HasOpenPaymentAsync(int invoiceId, CancellationToken token) =>
        database.PaymentTransactions.AnyAsync(payment => payment.InvoiceId == invoiceId &&
            payment.Purpose == "PublicationPayment" && (payment.Status == "Pending" || payment.Status == "Unknown"), token);

    private Task<ActivityRequest?> LockRequestAsync(int id, CancellationToken token) =>
        database.ActivityRequests
            .FromSqlInterpolated($"SELECT * FROM dbo.ActivityRequests WITH (ROWLOCK, XLOCK) WHERE RequestId = {id}")
            .SingleOrDefaultAsync(token);

    private Task<ActivityOffer?> LatestAsync(int id, CancellationToken token) =>
        database.ActivityOffers.Where(offer => offer.RequestId == id)
            .OrderByDescending(offer => offer.VersionNumber).FirstOrDefaultAsync(token);

    private const string StaleOffer = "The offer has changed or the reply was already recorded. Reopen the request to continue.";
}
