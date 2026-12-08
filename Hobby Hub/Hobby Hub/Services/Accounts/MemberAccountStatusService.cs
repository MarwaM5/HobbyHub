using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

public class MemberAccountStatusService(ApplicationDbContext database, UserManager<ApplicationUser> users,
    TimeProvider clock)
{
    public async Task<MemberAccountStatusReview?> ReviewAsync(string accountId, CancellationToken token)
    {
        var account = await users.FindByIdAsync(accountId);
        if (!await IsManageableAsync(account))
            return null;

        var memberId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        return memberId is null ? null : await ReadBookingsAsync(memberId.Value, token);
    }

    public async Task<string?> SetAsync(string accountId, bool deactivate, CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var account = await LockAccountAsync(database, accountId, token);
        if (account is null || !await IsManageableAsync(account))
            return "This action is available for member accounts only.";

        var memberId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (memberId is null) return "This account has no member profile.";
        if (account.IsDeactivated == deactivate) return null;

        if (deactivate)
        {
            var review = await ReadBookingsAsync(memberId.Value, token);
            if (review.UnresolvedCheckoutAttempts.Count > 0 || review.UpcomingPaidBookings.Count > 0)
                return "Resolve the pending payments and upcoming paid bookings before deactivating this member.";
        }

        account.LockoutEnabled = true;
        account.LockoutEnd = deactivate ? ApplicationUser.DisabledUntil : null;
        account.AccessFailedCount = 0;
        var result = await users.UpdateSecurityStampAsync(account);
        if (!result.Succeeded) return "The account could not be updated. Refresh and try again.";
        await transaction.CommitAsync(token);
        return null;
    }

    // Checkout and account changes acquire this row lock before changing a member's bookings.
    public static Task<ApplicationUser?> LockAccountAsync(ApplicationDbContext database, string accountId,
        CancellationToken token) =>
        database.Users.FromSqlInterpolated($"SELECT * FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {accountId}")
            .SingleOrDefaultAsync(token);

    private async Task<bool> IsManageableAsync(ApplicationUser? account) =>
        account is not null && await users.IsInRoleAsync(account, AccountRoles.User) &&
        !await users.IsInRoleAsync(account, AccountRoles.Admin);

    private async Task<MemberAccountStatusReview> ReadBookingsAsync(int memberId, CancellationToken token)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var bookings = await (from enrollment in database.Enrollments.AsNoTracking()
                              join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
                              where enrollment.UserId == memberId &&
                                  (enrollment.Status == "PendingPayment" || enrollment.Status == "Confirmed" &&
                                      (database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                                          .Max(session => (DateTime?)session.EndsAt) ?? activity.BookingClosesAt) > now)
                              orderby activity.Title
                              select new
                              {
                                  activity.Title, enrollment.Status, enrollment.BookedPriceFils, enrollment.HoldExpiresAt,
                                  Payment = database.PaymentTransactions
                                      .Where(payment => payment.EnrollmentId == enrollment.EnrollmentId &&
                                          payment.Purpose == "EnrollmentPayment" &&
                                          (enrollment.Status != "Confirmed" || payment.Status == "Succeeded"))
                                      .OrderByDescending(payment => payment.TransactionId)
                                      .Select(payment => new { payment.ExecutionMode, payment.Status }).FirstOrDefault()
                              })
            .ToListAsync(token);
        return new MemberAccountStatusReview(
            bookings.Where(row => row.Status == "PendingPayment" &&
                (row.Payment is null ? row.HoldExpiresAt > now :
                    row.Payment.Status == "Succeeded" ||
                    (row.Payment.Status is "Created" or "Pending" or "Unknown") &&
                        (row.Payment.ExecutionMode != "Demo" || row.HoldExpiresAt > now)))
                .Select(row => new MemberCheckoutReview(row.Title, row.Payment?.ExecutionMode == "Demo",
                    row.Payment?.Status == "Succeeded" ? "paidPendingConfirmation" :
                        row.HoldExpiresAt <= now || row.Payment?.Status == "Unknown" ? "unknown" : "inProgress"))
                .ToList(),
            bookings.Where(row => row.Status == "Confirmed" && row.BookedPriceFils > 0)
                .Select(row => new MemberPaidBookingReview(row.Title, row.Payment?.ExecutionMode == "Demo")).ToList(),
            bookings.Where(row => row.Status == "Confirmed" && row.BookedPriceFils == 0).Select(row => row.Title).ToList());
    }
}

public record MemberCheckoutReview(string Title, bool IsDemo, string Status);
public record MemberPaidBookingReview(string Title, bool IsDemo);

public record MemberAccountStatusReview(List<MemberCheckoutReview> UnresolvedCheckoutAttempts, List<MemberPaidBookingReview> UpcomingPaidBookings,
    List<string> UpcomingFreeBookings);
