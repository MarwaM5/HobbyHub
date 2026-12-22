using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

public class PaidEnrollmentService(ApplicationDbContext database, TimeProvider timeProvider)
{
    public async Task<PaidEnrollmentResult> ReserveAsync(int activityId, string accountId, TimeSpan holdDuration,
        CancellationToken cancellationToken, bool useLocalDemo = false, DateTime? bookingPreviewTime = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(holdDuration, TimeSpan.FromSeconds(1));

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        if (await MemberAccountStatusService.LockAccountAsync(database, accountId, cancellationToken) is not { IsDeactivated: false })
            return new(PaidEnrollmentState.MemberRequired);

        var memberId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(cancellationToken);
        if (memberId is null) return new(PaidEnrollmentState.MemberRequired);

        var activity = await ActivitySeats.LockAsync(database, activityId, cancellationToken);
        if (activity is null) return new(PaidEnrollmentState.Unavailable);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var enrollment = await database.Enrollments.SingleOrDefaultAsync(
            row => row.ActivityId == activityId && row.UserId == memberId, cancellationToken);
        if (enrollment?.Status == "Confirmed") return new(PaidEnrollmentState.AlreadyConfirmed);

        var executionMode = useLocalDemo ? "Demo" : "Sandbox";
        if (enrollment is not null)
        {
            var attempt = await database.PaymentTransactions.AsNoTracking()
                .Where(row => row.EnrollmentId == enrollment.EnrollmentId && row.Purpose == "EnrollmentPayment")
                .OrderByDescending(row => row.TransactionId).FirstOrDefaultAsync(cancellationToken);

            if (attempt is { ExecutionMode: "Demo", Status: "Pending" } && enrollment.HoldExpiresAt <= now)
            {
                var expired = await database.PaymentTransactions.SingleAsync(
                    row => row.TransactionId == attempt.TransactionId, cancellationToken);
                expired.Status = "Expired";
                enrollment.Status = "Expired";
            }
            else if (!useLocalDemo && enrollment.Status == "PendingPayment" &&
                attempt is not null && CliqCheckoutService.CanResume(attempt, now))
            {
                if (enrollment.HoldExpiresAt is not { } hold || hold <= now)
                {
                    if (!await ActivitySeats.IsBookableAsync(database, activity, now, cancellationToken))
                        return new(PaidEnrollmentState.Unavailable);

                    var heldSeats = await ActivitySeats.Reserved(database.Enrollments, now)
                        .CountAsync(row => row.ActivityId == activityId, cancellationToken);
                    if (heldSeats >= activity.Capacity) return new(PaidEnrollmentState.SoldOut);

                    enrollment.HoldExpiresAt = now.Add(holdDuration);
                    await database.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }
                return new(PaidEnrollmentState.AlreadyPending, attempt.TransactionId, enrollment.HoldExpiresAt);
            }
            else if (attempt?.Status is "Created" or "Pending" or "Unknown" or "Succeeded")
            {
                // An expired seat hold does not establish the outcome of the original payment attempt.
                var state = enrollment.Status == "PendingPayment" && enrollment.HoldExpiresAt > now &&
                    attempt.Status is "Created" or "Pending" && attempt.ExecutionMode == executionMode
                    ? PaidEnrollmentState.AlreadyPending : PaidEnrollmentState.NeedsReconciliation;
                return new(state, attempt.TransactionId, enrollment.HoldExpiresAt);
            }

            if (enrollment.Status == "PendingPayment") return new(PaidEnrollmentState.NeedsReconciliation);
        }

        // Preview time controls the listing window in the local demo. Seat holds use real elapsed time.
        var bookingTime = useLocalDemo ? bookingPreviewTime ?? now : now;
        if (activity.TicketPriceFils <= 0 || !await ActivitySeats.IsBookableAsync(database, activity, bookingTime, cancellationToken))
            return new(PaidEnrollmentState.Unavailable);

        var reserved = await ActivitySeats.Reserved(database.Enrollments, now)
            .CountAsync(row => row.ActivityId == activityId, cancellationToken);
        if (reserved >= activity.Capacity) return new(PaidEnrollmentState.SoldOut);

        if (enrollment is null)
        {
            enrollment = new Enrollment { UserId = memberId.Value, ActivityId = activityId, CreatedAt = now };
            database.Enrollments.Add(enrollment);
        }
        enrollment.Status = "PendingPayment";
        enrollment.HoldExpiresAt = now.Add(holdDuration);
        enrollment.BookedPriceFils = activity.TicketPriceFils;
        enrollment.BookedCommissionPercent = activity.CommissionPercent;
        enrollment.ConfirmedAt = null;
        await database.SaveChangesAsync(cancellationToken);

        var attemptKey = Guid.NewGuid();
        var payment = new PaymentTransaction
        {
            Purpose = "EnrollmentPayment",
            EnrollmentId = enrollment.EnrollmentId,
            Method = "CliQ",
            PaymentProvider = useLocalDemo ? "HobbyHub Local Demo" : "JoPACC",
            TransferReference = useLocalDemo ? $"LOCAL-{attemptKey:N}" : null,
            ExecutionMode = executionMode,
            AmountFils = enrollment.BookedPriceFils,
            PaymentRequestKey = attemptKey.ToString(),
            StartedAt = now,
            Status = useLocalDemo ? "Pending" : "Created"
        };
        database.PaymentTransactions.Add(payment);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(PaidEnrollmentState.Reserved, payment.TransactionId, enrollment.HoldExpiresAt);
    }
}

public enum PaidEnrollmentState
{
    Reserved,
    AlreadyPending,
    AlreadyConfirmed,
    NeedsReconciliation,
    SoldOut,
    MemberRequired,
    Unavailable
}

public record PaidEnrollmentResult(PaidEnrollmentState State, int? PaymentId = null, DateTime? HoldExpiresAt = null);
