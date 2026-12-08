using System.Data;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public class ActivityPublicationService(ApplicationDbContext database)
{
    public static bool MatchesFee(decimal? amountJod, long feeFils) =>
        feeFils > 0 && amountJod == feeFils / 1000m;

    public async Task<string?> RecordReceiptAsync(int id, string? accountId, PublicationReceiptForm form,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, ActivitySubmissionRules.Amman));
        var reference = form.Reference.Trim();
        if (!form.Confirmed || form.ReceivedOn == default || form.ReceivedOn > today || reference.Length < 3)
            return "Confirm the verified payment and enter its receipt date and transfer reference.";

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var request = await database.ActivityRequests.FindAsync([id], cancellationToken);
        var offer = await LatestAcceptedAsync(id, form.OfferId, cancellationToken);
        if (request?.ReviewStatus != "AwaitingFees" || offer is null || offer.ReceivingMethod is null)
            return "This request does not have an accepted offer awaiting a receipt.";
        if (ActivityOfferService.HasExpired(offer.PublishAt, DateTime.UtcNow))
            return ActivityOfferService.ExpiredOffer;

        var fee = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (!MatchesFee(form.AmountJod, fee))
            return "The received amount must match the accepted publication fees.";
        var acceptedDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(offer.RepliedAt!.Value, DateTimeKind.Utc), ActivitySubmissionRules.Amman));
        if (form.ReceivedOn < acceptedDay)
            return "The receipt date must be on or after the organizer accepted the offer.";

        if (await database.PaymentTransactions.AnyAsync(payment => payment.Purpose == "PublicationPayment" &&
            payment.Status == "Succeeded" && payment.TransferReference == reference, cancellationToken))
            return "This transfer reference is already recorded for a publication receipt.";

        var adminId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(cancellationToken);
        if (adminId is null) return "The signed-in administrator profile is unavailable.";

        var invoice = await database.Invoices.SingleOrDefaultAsync(item => item.OfferId == offer.OfferId, cancellationToken);
        if (invoice?.Status is "Paid" or "Void") return "This invoice already has a final status.";
        if (invoice is null)
        {
            invoice = new Invoice
            {
                InvoiceNumber = $"HH-PUB-{offer.OfferId}", OfferId = offer.OfferId, IssuedAt = offer.RepliedAt.Value,
                CreatedByUserId = adminId.Value, ListingChargeFils = offer.ListingFeeFils,
                HomepageChargeFils = offer.HomepageFeeFils
            };
            database.Invoices.Add(invoice);
        }
        invoice.Status = "Paid";
        await database.SaveChangesAsync(cancellationToken);

        var paidOn = ActivitySubmissionRules.ToUtc(form.ReceivedOn.ToDateTime(TimeOnly.MinValue));
        database.PaymentTransactions.Add(new PaymentTransaction
        {
            Purpose = "PublicationPayment", InvoiceId = invoice.InvoiceId, Method = offer.ReceivingMethod,
            PaymentProvider = offer.ReceivingProvider, AmountFils = fee, Status = "Succeeded", ExecutionMode = "External",
            PaymentRequestKey = $"publication-offer-{offer.OfferId}", StartedAt = paidOn, ConfirmedAt = paidOn,
            TransferReference = reference
        });
        request.ReviewStatus = "ReadyToPublish";
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task<string?> ScheduleAsync(int id, int offerId, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var request = await database.ActivityRequests.FindAsync([id], cancellationToken);
        var offer = await LatestAcceptedAsync(id, offerId, cancellationToken);
        if (request?.ReviewStatus != "ReadyToPublish" || offer is null)
            return "The latest offer must be accepted and any fees verified before scheduling.";

        var fee = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (fee > 0 && !await HasVerifiedReceiptAsync(offer.OfferId, fee, cancellationToken))
            return "Verify the publication receipt before scheduling.";

        var activity = await database.Activities.SingleAsync(item => item.ActivityId == request.ActivityId, cancellationToken);
        var firstSession = await database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
            .MinAsync(session => (DateTime?)session.StartsAt, cancellationToken);
        var now = DateTime.UtcNow;
        if (ActivityOfferService.HasExpired(offer.PublishAt, now))
            return fee > 0 ? ActivityOfferService.ExpiredPaidOffer : ActivityOfferService.ExpiredOffer;
        if (activity.Status != "Draft" || firstSession is null || offer.BookingClosesAt <= now ||
            offer.PublishAt >= offer.BookingClosesAt || offer.BookingClosesAt > firstSession.Value)
            return "The accepted publication window is no longer valid.";
        if (activity.OrganizerId is null ||
            activity.Delivery == "Online" && string.IsNullOrWhiteSpace(activity.ZoomLink) ||
            activity.Delivery == "InPerson" && string.IsNullOrWhiteSpace(activity.VenueAddress))
            return "Check the organizer and the activity’s venue or online meeting details.";
        if (!await database.Hobbies.AnyAsync(hobby => hobby.HobbyId == activity.HobbyId && hobby.IsActive &&
            hobby.Category.IsActive && database.Categories.Any(category => category.CategoryId == activity.CategoryId &&
                category.IsActive), cancellationToken))
            return "The activity’s hobby and categories must be active before scheduling.";

        activity.PublishAt = offer.PublishAt;
        activity.BookingClosesAt = offer.BookingClosesAt;
        activity.IsHomepageFeatured = offer.IsHomepageFeatured;
        activity.TicketPriceFils = offer.TicketPriceFils;
        activity.CommissionPercent = offer.CommissionPercent;
        activity.PublishedAt = now;
        activity.Status = "Published";
        request.ReviewStatus = "Published";
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    private async Task<ActivityOffer?> LatestAcceptedAsync(int id, int offerId, CancellationToken cancellationToken)
    {
        var offer = await database.ActivityOffers.Where(item => item.RequestId == id)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(cancellationToken);
        return offer?.OfferId == offerId && offer.ReplyDecision == "Accepted" && offer.RepliedAt.HasValue ? offer : null;
    }

    private Task<bool> HasVerifiedReceiptAsync(int offerId, long amount, CancellationToken cancellationToken) =>
        (from invoice in database.Invoices
         join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
         where invoice.OfferId == offerId && invoice.Status == "Paid" &&
             payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" && payment.AmountFils == amount
         select payment.TransactionId).AnyAsync(cancellationToken);
}
