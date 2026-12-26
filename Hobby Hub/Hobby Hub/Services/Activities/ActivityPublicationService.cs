using System.Data;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public class ActivityPublicationService(ApplicationDbContext database, IWebHostEnvironment environment,
    IConfiguration configuration, PublicationCheckoutService checkout)
{
    internal static Invoice CreateInvoice(ActivityOffer offer) => new()
    {
        InvoiceNumber = $"HH-PUB-{offer.OfferId}",
        OfferId = offer.OfferId,
        Status = "Issued",
        IssuedAt = offer.RepliedAt!.Value,
        DueAt = offer.PublishAt,
        CreatedByUserId = offer.PreparedByUserId,
        ListingChargeFils = offer.ListingFeeFils,
        HomepageChargeFils = offer.HomepageFeeFils
    };

    public static bool MatchesFee(decimal? amountJod, long feeFils) =>
        feeFils > 0 && amountJod == feeFils / 1000m;

    public async Task<string?> RecordReceiptAsync(int id, string? accountId, PublicationReceiptForm form,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, ActivitySubmissionRules.Amman));
        var reference = form.Reference.Trim();
        if (!form.Confirmed || form.ReceivedOn == default || form.ReceivedOn > today || reference.Length < 3)
            return "Confirm the payment, then enter its date and transfer number.";

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var request = await LockRequestAsync(id, cancellationToken);
        var offer = await LatestAcceptedAsync(id, form.OfferId, cancellationToken);
        if (request?.ReviewStatus != "AwaitingFees" || offer is null || offer.ReceivingMethod is null)
            return "This request is not waiting for a payment.";
        if (ActivityOfferService.HasExpired(offer.PublishAt, DateTime.UtcNow))
            return ActivityOfferService.ExpiredOffer;

        if (offer.ReplyChannel == "Portal" && checkout.CanStart(offer))
            return "This organizer pays by CliQ from their account.";

        var fee = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (!MatchesFee(form.AmountJod, fee))
            return "The amount must be the same as the publishing fee.";
        var acceptedDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(offer.RepliedAt!.Value, DateTimeKind.Utc), ActivitySubmissionRules.Amman));
        if (form.ReceivedOn < acceptedDay)
            return "The payment date can’t be before the organizer accepted the offer.";

        if (await database.PaymentTransactions.AnyAsync(payment => payment.Purpose == "PublicationPayment" &&
            payment.Status == "Succeeded" && payment.TransferReference == reference, cancellationToken))
            return "This transfer number is already used for another payment.";

        var adminId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(cancellationToken);
        if (adminId is null) return "Your administrator account was not found. Log in again.";

        var invoice = await database.Invoices.SingleOrDefaultAsync(item => item.OfferId == offer.OfferId, cancellationToken);
        if (invoice is not null && await database.PaymentTransactions.AnyAsync(payment =>
            payment.InvoiceId == invoice.InvoiceId && payment.Purpose == "PublicationPayment" &&
            (payment.ExecutionMode == "Sandbox" || payment.ExecutionMode == "Demo"), cancellationToken))
            return "The organizer already started a payment for this fee.";
        if (invoice?.Status is "Paid" or "Void") return "This fee is already finished.";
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
        var request = await LockRequestAsync(id, cancellationToken);
        var offer = await LatestAcceptedAsync(id, offerId, cancellationToken);
        if (request?.ReviewStatus != "ReadyToPublish" || offer is null)
            return "The organizer has to accept the offer and pay the fee before you publish.";

        var fee = offer.ListingFeeFils + offer.HomepageFeeFils;
        if (fee > 0 && !await HasVerifiedReceiptAsync(offer.OfferId, fee, cancellationToken))
            return "Check the payment of the publishing fee before you publish.";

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
            return "Check the organizer and the place or the online meeting.";
        if (!await database.Hobbies.AnyAsync(hobby => hobby.HobbyId == activity.HobbyId && hobby.IsActive &&
            hobby.Category.IsActive && database.Categories.Any(category => category.CategoryId == activity.CategoryId &&
                category.IsActive), cancellationToken))
            return "The activity’s hobby and categories must be active before publishing.";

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

    private Task<ActivityRequest?> LockRequestAsync(int id, CancellationToken token) =>
        database.ActivityRequests
            .FromSqlInterpolated($"SELECT * FROM dbo.ActivityRequests WITH (ROWLOCK, XLOCK) WHERE RequestId = {id}")
            .SingleOrDefaultAsync(token);

    private async Task<ActivityOffer?> LatestAcceptedAsync(int id, int offerId, CancellationToken cancellationToken)
    {
        var offer = await database.ActivityOffers.Where(item => item.RequestId == id)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(cancellationToken);
        return offer?.OfferId == offerId && offer.ReplyDecision == "Accepted" && offer.RepliedAt.HasValue ? offer : null;
    }

    private Task<bool> HasVerifiedReceiptAsync(int offerId, long amount, CancellationToken cancellationToken)
    {
        var allowDemo = environment.IsDevelopment() && configuration.GetValue<bool>("CliqSandbox:EnablePaymentSimulation");
        // PayPal Sandbox itself confirmed these payments, so no simulation setting is needed.
        var allowPayPal = environment.IsDevelopment();
        return (from invoice in database.Invoices
         join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
         where invoice.OfferId == offerId && invoice.Status == "Paid" &&
             payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" && payment.AmountFils == amount &&
             (payment.ExecutionMode == "External" || payment.ExecutionMode == "Demo" && allowDemo ||
                 payment.ExecutionMode == "Sandbox" && payment.Method == "PayPal" && allowPayPal)
         select payment.TransactionId).AnyAsync(cancellationToken);
    }
}
