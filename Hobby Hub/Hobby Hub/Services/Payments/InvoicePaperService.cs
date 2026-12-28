using Hobby_Hub.Data;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

// Builds the printable papers from saved records. It only reads.
// The owner arguments limit the paper to its owner. The administrator passes null and can open every paper.
public class InvoicePaperService(ApplicationDbContext database, OrganizerSettlementService settlements, SiteSettingsService site)
{
    public async Task<InvoicePaper?> PublishingInvoiceAsync(int requestId, int? organizerId, CancellationToken token)
    {
        var row = await (from request in database.ActivityRequests.AsNoTracking()
            join activity in database.Activities on request.ActivityId equals activity.ActivityId
            where request.RequestId == requestId && (organizerId == null || activity.OrganizerId == organizerId)
            let offer = database.ActivityOffers.Where(item => item.RequestId == requestId && item.ReplyDecision == "Accepted")
                .OrderByDescending(item => item.VersionNumber).FirstOrDefault()
            where offer != null && offer.ListingFeeFils + offer.HomepageFeeFils > 0
            let invoice = database.Invoices.FirstOrDefault(item => item.OfferId == offer.OfferId)
            let payment = database.PaymentTransactions.Where(item => invoice != null && item.InvoiceId == invoice.InvoiceId &&
                item.Purpose == "PublicationPayment" && item.Status == "Succeeded")
                .OrderByDescending(item => item.TransactionId).FirstOrDefault()
            select new { request, activity.Title, activity.TicketPriceFils, offer, invoice, payment }).SingleOrDefaultAsync(token);
        if (row is null) return null;

        var period = $"{Amman(row.offer.PublishAt)} to {Amman(row.offer.BookingClosesAt)}";
        var lines = new List<InvoiceLine>
        {
            new("Shown on the Classes page", row.offer.ListingFeeFils > 0 ? period : "Included with a paid class or event", row.offer.ListingFeeFils)
        };
        if (row.offer.IsHomepageFeatured) lines.Add(new("Shown on the homepage", period, row.offer.HomepageFeeFils));

        var isPaid = row.payment is not null;
        var reason = (isPaid ? "The organizer paid HobbyHub " : "The organizer pays HobbyHub ") +
            (row.offer.IsHomepageFeatured ? "to publish this activity and show it on the homepage." : "to publish this activity.");
        var contactEmail = await ContactEmailAsync(token);

        return new InvoicePaper(row.invoice?.InvoiceNumber ?? $"HH-PUB-{row.offer.OfferId}", isPaid ? "Publishing fee receipt" : "Publishing fee bill",
            row.Title, reason, [row.request.SubmittedBusinessName, row.request.SubmitterName, row.request.SubmitterEmail],
            HobbyHubParty(contactEmail), lines, row.payment?.ConfirmedAt, row.invoice?.DueAt ?? row.offer.PublishAt, row.payment?.Method,
            row.payment?.TransferReference ?? row.payment?.ProviderInstructionId, IsTest(row.payment?.ExecutionMode),
            contactEmail);
    }

    public async Task<InvoicePaper?> PayoutStatementAsync(int activityId, int? organizerId, CancellationToken token)
    {
        var owner = await database.Activities.Where(activity => activity.ActivityId == activityId)
            .Select(activity => activity.OrganizerId).SingleOrDefaultAsync(token);
        if (owner is null || organizerId is not null && owner != organizerId) return null;

        // The same calculation that the payments page uses, so the two always agree.
        var proceeds = (await settlements.ReadOrganizerProceedsAsync(owner.Value, token))
            .SingleOrDefault(item => item.ActivityId == activityId && item.Recorded);
        var payout = await database.OrganizerPayouts.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ActivityId == activityId && item.Status == "Paid", token);
        if (proceeds is null || payout is null) return null;

        var business = await database.Organizers.Where(item => item.OrganizerId == owner)
            .Select(item => item.BusinessName).SingleAsync(token);
        var bookings = proceeds.PaidBookings == 1 ? "1 paid booking" : $"{proceeds.PaidBookings} paid bookings";
        InvoiceLine[] lines =
        [
            new("Bookings", bookings, proceeds.GrossFils),
            new("HobbyHub keeps", "Taken from each paid booking", -proceeds.CommissionFils)
        ];
        var contactEmail = await ContactEmailAsync(token);
        return new InvoicePaper($"HH-PAY-{payout.PayoutId}", "Earnings receipt", proceeds.Title,
            "HobbyHub paid the organizer the money this activity earned.", HobbyHubParty(contactEmail),
            [business, $"{payout.RecipientName}, {payout.ReceivingProvider}", MaskAccount(payout.RecipientAccountNumber)],
            lines, payout.PaidAt, null, payout.TransferMethod, proceeds.Reference, proceeds.Test, contactEmail);
    }

    public async Task<InvoicePaper?> BookingReceiptAsync(int enrollmentId, int? userId, CancellationToken token)
    {
        var row = await (from enrollment in database.Enrollments.AsNoTracking()
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            join member in database.UserProfiles on enrollment.UserId equals member.UserId
            join payment in database.PaymentTransactions on enrollment.EnrollmentId equals payment.EnrollmentId
            where enrollment.EnrollmentId == enrollmentId && (userId == null || enrollment.UserId == userId) &&
                enrollment.Status == "Confirmed" && payment.Purpose == "EnrollmentPayment" && payment.Status == "Succeeded"
            orderby payment.TransactionId descending
            select new
            {
                activity.Title, activity.Delivery, activity.VenueAddress, member.FullName, member.IdentityUser.Email, payment,
                FirstSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Min(session => (DateTime?)session.StartsAt)
            }).FirstOrDefaultAsync(token);
        if (row is null) return null;

        var place = row.Delivery == "Online" ? "Online" : row.VenueAddress;
        var detail = row.FirstSession is { } first ? $"First session {Amman(first)}. {place}" : place ?? "";
        var contactEmail = await ContactEmailAsync(token);
        return new InvoicePaper($"HH-BK-{enrollmentId}", "Booking receipt", row.Title,
            "The member paid HobbyHub for one seat in this activity.", [row.FullName, "Member", row.Email ?? ""],
            HobbyHubParty(contactEmail), [new("One seat", detail, row.payment.AmountFils)],
            row.payment.ConfirmedAt, null, row.payment.Method,
            row.payment.TransferReference ?? row.payment.ProviderInstructionId, IsTest(row.payment.ExecutionMode),
            contactEmail);
    }

    // The member's own confirmed booking of one activity.
    public async Task<int?> FindEnrollmentAsync(int activityId, string accountId, CancellationToken token) =>
        await (from enrollment in database.Enrollments
            join member in database.UserProfiles on enrollment.UserId equals member.UserId
            where enrollment.ActivityId == activityId && member.IdentityUserId == accountId && enrollment.Status == "Confirmed"
            select (int?)enrollment.EnrollmentId).FirstOrDefaultAsync(token);

    private async Task<string> ContactEmailAsync(CancellationToken token) => (await site.ReadPublicAsync(token)).Contact.Email;

    private static string[] HobbyHubParty(string contactEmail) => ["HobbyHub", "Amman, Jordan", contactEmail];

    // Only an External record is a real transfer. The paper says so for the others.
    private static bool IsTest(string? mode) => mode is "Demo" or "Sandbox";

    // A printed page is easy to pass on, so it shows only the end of the account number.
    private static string MaskAccount(string account) =>
        account.Contains('@') ? $"{account[..1]}•••{account[account.IndexOf('@')..]}" :
        account.Length <= 8 ? account : $"{account[..2]}•• •••• {account[^4..]}";

    private static string Amman(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc),
        ActivitySubmissionRules.Amman).ToString("d MMM yyyy, HH:mm");
}
