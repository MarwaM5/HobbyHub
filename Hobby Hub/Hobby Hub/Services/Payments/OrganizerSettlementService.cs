using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

public class OrganizerSettlementService(ApplicationDbContext database, ActivityPreviewClock previewClock)
{
    public async Task<object> ReadAsync(CancellationToken token)
    {
        var bookings = await (from enrollment in ActivitySeats.Reserved(database.Enrollments.AsNoTracking(), DateTime.UtcNow)
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            join member in database.UserProfiles on enrollment.UserId equals member.UserId
            orderby enrollment.EnrollmentId descending
            select new
            {
                enrollment.ActivityId, User = member.FullName, Activity = activity.Title,
                PriceFils = enrollment.BookedPriceFils,
                Payment = database.PaymentTransactions.Where(payment => payment.EnrollmentId == enrollment.EnrollmentId &&
                    payment.Purpose == "EnrollmentPayment").OrderByDescending(payment => payment.TransactionId)
                    .Select(payment => new { payment.AmountFils, payment.Status, payment.ExecutionMode }).FirstOrDefault(),
                enrollment.BookedCommissionPercent
            }).ToListAsync(token);

        var paid = await ConfirmedPayments().ToListAsync(token);
        var activityIds = paid.Select(row => row.ActivityId).Distinct().ToArray();
        var activities = await (from activity in database.Activities
            join organizer in database.Organizers on activity.OrganizerId equals organizer.OrganizerId
            where activityIds.Contains(activity.ActivityId)
            select new
            {
                activity.ActivityId, activity.Title, Organizer = organizer.BusinessName,
                LastSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Max(session => (DateTime?)session.EndsAt),
                Request = database.ActivityRequests.Where(request => request.ActivityId == activity.ActivityId)
                    .OrderByDescending(request => request.RequestId).FirstOrDefault(),
                OrganizerAccount = organizer,
                Payout = database.OrganizerPayouts.SingleOrDefault(payout => payout.ActivityId == activity.ActivityId),
                Receipt = (from payout in database.OrganizerPayouts
                           join payment in database.PaymentTransactions on payout.PayoutId equals payment.PayoutId
                           where payout.ActivityId == activity.ActivityId && payment.Status == "Succeeded"
                           select new { payment.TransferReference, payment.ExecutionMode }).FirstOrDefault()
            }).AsNoTracking().ToListAsync(token);
        var payoutIds = activities.Where(activity => activity.Payout?.Status == "Paid")
            .Select(activity => activity.Payout!.PayoutId).ToArray();
        var settledBookings = (await database.OrganizerPayoutEnrollments.AsNoTracking()
            .Where(link => payoutIds.Contains(link.PayoutId)).ToListAsync(token))
            .ToLookup(link => link.PayoutId, link => link.EnrollmentId);
        var paymentsByActivity = paid.ToLookup(row => row.ActivityId);
        var settlements = activities.Select(activity =>
        {
            var payments = paymentsByActivity[activity.ActivityId];
            var external = payments.Where(row => row.Mode == "External").ToList();
            var simulated = activity.Receipt is { } receipt ? receipt.ExecutionMode == "Demo" : external.Count == 0;
            var included = activity.Payout is { Status: "Paid" } payout
                ? payments.Where(row => settledBookings[payout.PayoutId].Contains(row.EnrollmentId))
                : simulated ? payments : external;
            var gross = included.Sum(row => row.AmountFils);
            var commission = included.Sum(row => Commission(row.AmountFils, row.Percent));
            var organizer = activity.OrganizerAccount;
            var request = activity.Request;
            var saved = activity.Payout;
            var settled = saved?.Status == "Paid";
            var recipient = new
            {
                Name = settled ? saved!.RecipientName : request?.PayoutAccountName ?? organizer.PayoutAccountName,
                Method = settled ? saved!.TransferMethod.ToLowerInvariant() : "cliq",
                Provider = settled ? saved!.ReceivingProvider : request?.PayoutProvider ?? organizer.PayoutProvider,
                Identifier = settled ? saved!.RecipientAccountNumber :
                    request?.PayoutMethod == "CliQ" ? request.PayoutAccountNumber :
                    request?.PayoutMethod is null && organizer.PayoutMethod == "CliQ" ? organizer.PayoutAccountNumber : null
            };
            return new
            {
                Id = activity.ActivityId, activity.Title, activity.Organizer, Recipient = recipient,
                Status = settled ? "paidOut" : "pending", Simulated = simulated,
                Ready = activity.LastSession is { } end &&
                    end <= (simulated ? previewClock.UtcNow : DateTime.UtcNow) && gross > commission,
                GrossFils = gross, CommissionFils = commission, PayableFils = settled ? saved!.AmountFils : gross - commission,
                TransferReference = activity.Receipt?.TransferReference, TransferDate = saved?.PaidAt is { } date ? AmmanDate(date) : (DateOnly?)null,
                RecipientSnapshot = recipient
            };
        }).ToArray();
        return new { Bookings = bookings, Settlements = settlements };
    }

    public async Task<DashboardSettlementTotals> ReadDashboardTotalsAsync(CancellationToken token)
    {
        var payments = await ConfirmedPayments().Where(payment => payment.Mode == "External").ToListAsync(token);
        var activityIds = payments.Select(payment => payment.ActivityId).Distinct().ToArray();
        var unsettledActivities = await database.Activities.AsNoTracking()
            .Where(activity => activityIds.Contains(activity.ActivityId) && activity.OrganizerId != null &&
                !database.OrganizerPayouts.Any(payout => payout.ActivityId == activity.ActivityId && payout.Status == "Paid"))
            .Select(activity => new
            {
                activity.ActivityId,
                LastSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Max(session => (DateTime?)session.EndsAt)
            }).ToListAsync(token);

        var paymentsByActivity = payments.ToLookup(payment => payment.ActivityId);
        var now = DateTime.UtcNow;
        var ready = 0;
        long outstanding = 0;
        foreach (var activity in unsettledActivities)
        {
            var share = paymentsByActivity[activity.ActivityId]
                .Sum(payment => payment.AmountFils - Commission(payment.AmountFils, payment.Percent));
            outstanding += share;
            if (share > 0 && activity.LastSession is { } last && last <= now) ready++;
        }

        return new DashboardSettlementTotals(
            payments.Sum(payment => Commission(payment.AmountFils, payment.Percent)), outstanding, ready);
    }

    public async Task<string?> RecordAsync(int activityId, string? accountId, SettlementTransfer form, CancellationToken token)
    {
        var name = form.Name?.Trim() ?? "";
        var provider = form.Provider?.Trim() ?? "";
        var identifier = form.Identifier?.Trim() ?? "";
        var reference = form.Reference?.Trim() ?? "";
        var simulated = form.Mode == "preview" && previewClock.CanPreview;
        if (!simulated && form.Mode != "external") return "Choose an available settlement mode.";
        var now = simulated ? previewClock.UtcNow : DateTime.UtcNow;
        if (!form.CheckedWithOrganizer || !form.ConfirmedReview ||
            !simulated && (!form.ExternalTransferCompleted || form.PaidOn is null ||
                form.PaidOn > AmmanDate(now) || reference.Length is < 3 or > 100) ||
            name.Length > 120 || provider.Length > 100 || (form.Notes?.Length ?? 0) > 500)
            return "Verify the completed transfer and enter its date and reference.";
        var accountError = ActivitySubmissionRules.ValidateReceivingDetails(name, provider, "cliq", identifier);
        if (accountError is not null) return accountError;

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var activity = await ActivitySeats.LockAsync(database, activityId, token);
        if (activity?.OrganizerId is null) return "The activity organizer is unavailable.";
        var finalSession = await database.ActivitySessions.Where(session => session.ActivityId == activityId)
            .MaxAsync(session => (DateTime?)session.EndsAt, token);
        if (finalSession is not { } ended || ended > now || !simulated && form.PaidOn < AmmanDate(ended))
            return "Record the transfer after the final session ends.";
        if (await database.OrganizerPayouts.AnyAsync(row => row.ActivityId == activityId, token))
            return "A settlement is already on record for this activity.";

        var activityPayments = await ConfirmedPayments().Where(row => row.ActivityId == activityId).ToListAsync(token);
        if (simulated && activityPayments.Any(row => row.Mode == "External"))
            return "Review the actual booking proceeds before settling this activity.";
        var payments = activityPayments.Where(row => simulated ? row.Mode != "External" : row.Mode == "External").ToList();
        var payable = payments.Sum(row => row.AmountFils - Commission(row.AmountFils, row.Percent));
        if (payable <= 0 || payable != form.ExpectedAmountFils)
            return "The eligible total changed. Reload and review the payout.";

        var adminId = await database.UserProfiles.Where(row => row.IdentityUserId == accountId)
            .Select(row => (int?)row.UserId).SingleOrDefaultAsync(token);
        if (adminId is null) return "The signed-in administrator profile is unavailable.";

        var paidAt = simulated ? now : ActivitySubmissionRules.ToUtc(form.PaidOn!.Value.ToDateTime(TimeOnly.MinValue));
        var payout = new OrganizerPayout
        {
            ActivityId = activityId, RecipientName = name, ReceivingProvider = provider, TransferMethod = "CliQ",
            RecipientAccountNumber = identifier, Status = "Paid", AmountFils = payable, CreatedByUserId = adminId.Value,
            CreatedAt = now, PaidAt = paidAt, Notes = form.Notes?.Trim()
        };
        database.OrganizerPayouts.Add(payout);
        await database.SaveChangesAsync(token);
        database.OrganizerPayoutEnrollments.AddRange(payments.Select(row =>
            new OrganizerPayoutEnrollment { PayoutId = payout.PayoutId, EnrollmentId = row.EnrollmentId }));
        database.PaymentTransactions.Add(new PaymentTransaction
        {
            Purpose = "OrganizerPayout", PayoutId = payout.PayoutId, Method = "CliQ", ExecutionMode = simulated ? "Demo" : "External",
            Status = "Succeeded", AmountFils = payable, PaymentRequestKey = $"organizer-payout-{activityId}",
            StartedAt = paidAt, ConfirmedAt = paidAt, TransferReference = simulated ? $"LOCAL-PAYOUT-{activityId}" : reference
        });
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    private IQueryable<BookingPayment> ConfirmedPayments() =>
        from payment in database.PaymentTransactions.AsNoTracking()
        join enrollment in database.Enrollments on payment.EnrollmentId equals enrollment.EnrollmentId
        where payment.Purpose == "EnrollmentPayment" && payment.Status == "Succeeded" &&
            enrollment.Status == "Confirmed" && payment.AmountFils == enrollment.BookedPriceFils
        select new BookingPayment
        {
            ActivityId = enrollment.ActivityId, EnrollmentId = enrollment.EnrollmentId,
            AmountFils = payment.AmountFils, Percent = enrollment.BookedCommissionPercent, Mode = payment.ExecutionMode
        };

    private static long Commission(long fils, decimal percent) =>
        (long)Math.Round(fils * percent / 100m, MidpointRounding.AwayFromZero);

    private static DateOnly AmmanDate(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc),
            ActivitySubmissionRules.Amman));

    private sealed class BookingPayment
    {
        public int ActivityId { get; init; }
        public int EnrollmentId { get; init; }
        public long AmountFils { get; init; }
        public decimal Percent { get; init; }
        public string Mode { get; init; } = "";
    }
}

public record DashboardSettlementTotals(long CommissionFils, long OutstandingFils, int Ready);

public record SettlementTransfer(string? Mode, string? Name, string? Provider, string? Identifier, bool CheckedWithOrganizer,
    bool ConfirmedReview, bool ExternalTransferCompleted, DateOnly? PaidOn, string? Reference,
    long ExpectedAmountFils, string? Notes);
