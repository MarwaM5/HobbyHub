using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public class FreeEnrollmentService(ApplicationDbContext database)
{
    public async Task<FreeEnrollmentResult> EnrollAsync(int activityId, string? accountId, CancellationToken token)
    {
        if (accountId is null) return FreeEnrollmentResult.MemberRequired;
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        if (await MemberAccountStatusService.LockAccountAsync(database, accountId, token) is not { IsDeactivated: false })
            return FreeEnrollmentResult.MemberRequired;

        var memberId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (memberId is null) return FreeEnrollmentResult.MemberRequired;

        var activity = await ActivitySeats.LockAsync(database, activityId, token);
        if (activity is null) return FreeEnrollmentResult.Unavailable;

        var enrollment = await database.Enrollments.SingleOrDefaultAsync(
            row => row.ActivityId == activityId && row.UserId == memberId, token);
        if (enrollment?.Status == "Confirmed") return FreeEnrollmentResult.Confirmed;

        var now = DateTime.UtcNow;
        if (!await ActivitySeats.IsBookableAsync(database, activity, now, token))
            return FreeEnrollmentResult.Unavailable;
        if (activity.TicketPriceFils != 0) return FreeEnrollmentResult.PaymentRequired;
        if (enrollment?.Status == "PendingPayment") return FreeEnrollmentResult.PaymentPending;

        var reserved = await ActivitySeats.Reserved(database.Enrollments, now)
            .CountAsync(row => row.ActivityId == activityId, token);
        if (reserved >= activity.Capacity) return FreeEnrollmentResult.SoldOut;

        if (enrollment is null)
        {
            enrollment = new Enrollment { ActivityId = activityId, UserId = memberId.Value, CreatedAt = now };
            database.Enrollments.Add(enrollment);
        }
        enrollment.Status = "Confirmed";
        enrollment.BookedPriceFils = 0;
        enrollment.BookedCommissionPercent = 0;
        enrollment.HoldExpiresAt = null;
        enrollment.ConfirmedAt = now;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return FreeEnrollmentResult.Confirmed;
    }

}

public enum FreeEnrollmentResult
{
    Confirmed,
    MemberRequired,
    Unavailable,
    PaymentRequired,
    PaymentPending,
    SoldOut
}
