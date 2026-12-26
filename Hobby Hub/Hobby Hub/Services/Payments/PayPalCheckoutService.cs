using System.Net;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

// A member pays for one seat with PayPal. The steps are: keep the seat, create the order, wait for the member to approve
// it in PayPal, then take the money and confirm the seat together.
public class PayPalCheckoutService(ApplicationDbContext database, PaidEnrollmentService reservations,
    CliqCheckoutService attempts, PayPalSandboxClient payPal, TimeProvider timeProvider)
{
    internal const string NoAnswer = "PayPal isn’t answering right now. Nothing was paid. Try again in a moment.";
    internal const string NotSure = "PayPal didn’t confirm the result. Press PayPal again to check this payment. You won’t pay twice.";
    internal const string StillChecking = "PayPal is still checking this payment. Look again in a few minutes.";
    internal const string NotApproved = "This payment isn’t approved in PayPal yet. Nothing was paid.";
    internal const string Declined = "PayPal couldn’t use this card or balance. Nothing was paid. Choose another one in PayPal.";

    public async Task<PayPalStep> StartAsync(int activityId, string accountId, TimeSpan holdDuration)
    {
        if (!payPal.Enabled) return new("unavailable", "PayPal isn’t available now.");
        try
        {
            // The member may have approved an earlier order and closed the page. Finish it, so they never pay twice.
            var old = await attempts.FindAttemptAsync(activityId, accountId, CancellationToken.None);
            if (IsUnfinished(old) && old!.ProviderMessageId is not null)
            {
                var order = await FindOrderAsync(old.ProviderMessageId);
                if (order is null) await CloseLostOrderAsync(old);
                else if (order.Status is "APPROVED" or "COMPLETED") return await FinishAsync(activityId, accountId);
            }

            var reservation = await reservations.ReserveAsync(activityId, accountId, holdDuration, CancellationToken.None,
                method: "PayPal");
            if (reservation.State == PaidEnrollmentState.AlreadyConfirmed) return new("confirmed", "Your booking is already confirmed.");
            if (reservation.State == PaidEnrollmentState.SoldOut) return new("unavailable", "This activity is sold out.");
            if (reservation.State is not (PaidEnrollmentState.Reserved or PaidEnrollmentState.AlreadyPending))
                return new("unavailable", "Booking is unavailable for this activity.");

            var payment = await database.PaymentTransactions.AsNoTracking()
                .SingleAsync(row => row.TransactionId == reservation.PaymentId);
            if (payment.ProviderMessageId is not null) return new("approve", "", payment.ProviderMessageId);

            var created = await payPal.CreateOrderAsync(payment.AmountFils, payment.PaymentRequestKey, "HobbyHub activity booking");
            await database.PaymentTransactions
                .Where(row => row.TransactionId == payment.TransactionId && row.Status == "Created")
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.ProviderMessageId, created.Id)
                    .SetProperty(row => row.Status, "Pending"));
            return new("approve", "", created.Id);
        }
        catch (PayPalException)
        {
            return new("retry", NoAnswer);
        }
    }

    public async Task<PayPalStep> FinishAsync(int activityId, string accountId)
    {
        // Lock the member and the seat first. A CliQ payment takes the same locks, so only one of them can finish.
        await using var transaction = await database.Database.BeginTransactionAsync();
        if (await MemberAccountStatusService.LockAccountAsync(database, accountId, CancellationToken.None) is not { IsDeactivated: false } ||
            await ActivitySeats.LockAsync(database, activityId, CancellationToken.None) is not { } activity)
            return new("unavailable", "This booking is not available.");

        var latest = await attempts.FindAttemptAsync(activityId, accountId, CancellationToken.None);
        if (latest is { Status: "Succeeded" }) return new("confirmed", "Your booking is already confirmed.");
        if (!IsUnfinished(latest) || latest!.ProviderMessageId is null)
            return new("unavailable", "This PayPal payment was closed. Nothing was paid. Start again.");

        var payment = await database.PaymentTransactions.SingleAsync(row => row.TransactionId == latest.TransactionId);
        var enrollment = await database.Enrollments.SingleAsync(row => row.EnrollmentId == payment.EnrollmentId);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        try
        {
            var order = await payPal.GetOrderAsync(payment.ProviderMessageId!);
            if (order.Status == "APPROVED")
            {
                // Check the seat before taking the money. Nothing was paid yet.
                if (await PaidEnrollmentService.FindSeatProblemAsync(database, activity, enrollment, now, CancellationToken.None) is { } problem)
                    return new("unavailable", problem);
                order = await payPal.CaptureOrderAsync(order.Id, payment.PaymentRequestKey);
            }
            if (order.Status != "COMPLETED") return new("pending", NotApproved);
            if (order.CaptureStatus is "DECLINED" or "FAILED")
            {
                payment.Status = "Failed";
                enrollment.Status = "PaymentFailed";
                enrollment.HoldExpiresAt = null;
                await database.SaveChangesAsync();
                await transaction.CommitAsync();
                return new("retry", Declined);
            }
            if (!PayPalSandboxClient.IsPaid(order, payment)) return new("pending", StillChecking);

            Complete(payment, order, now);
            enrollment.Status = "Confirmed";
            enrollment.ConfirmedAt = now;
            enrollment.HoldExpiresAt = null;
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return new("confirmed", "Payment received. Your booking is confirmed.");
        }
        catch (PayPalException error)
        {
            return Explain(error);
        }
    }

    // Before the member moves to CliQ: a PayPal payment that already took the money has to be finished first.
    public async Task<bool> HasTakenMoneyAsync(int activityId, string accountId)
    {
        var payment = await attempts.FindAttemptAsync(activityId, accountId, CancellationToken.None);
        return IsUnfinished(payment) && payment!.ProviderMessageId is not null &&
            await FindOrderAsync(payment.ProviderMessageId) is { Status: "COMPLETED" };
    }

    internal static bool IsUnfinished(PaymentTransaction? payment) =>
        payment is { Method: "PayPal", Status: "Created" or "Pending" };

    internal static PayPalStep Explain(PayPalException error) => error switch
    {
        { Issue: "INSTRUMENT_DECLINED" } => new("declined", Declined),
        { Status: >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError } => new("retry", NoAnswer),
        _ => new("pending", NotSure)
    };

    // The Sandbox mode stays in the record, so receipts always say that no real money moved.
    internal static void Complete(PaymentTransaction payment, PayPalOrder order, DateTime now)
    {
        payment.Status = "Succeeded";
        payment.ConfirmedAt = now;
        payment.ProviderInstructionId = order.CaptureId;
        payment.TransferReference = order.CaptureId;
    }

    // PayPal forgets an order that nobody approved for some hours.
    private async Task<PayPalOrder?> FindOrderAsync(string orderId)
    {
        try { return await payPal.GetOrderAsync(orderId); }
        catch (PayPalException error) when (error.Status == HttpStatusCode.NotFound) { return null; }
    }

    private async Task CloseLostOrderAsync(PaymentTransaction payment)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();
        await database.PaymentTransactions.Where(row => row.TransactionId == payment.TransactionId && row.Status == "Pending")
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, "Expired"));
        await database.Enrollments.Where(row => row.EnrollmentId == payment.EnrollmentId && row.Status == "PendingPayment")
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, "Expired")
                .SetProperty(row => row.HoldExpiresAt, (DateTime?)null));
        await transaction.CommitAsync();
    }
}

// What the PayPal button does next: approve (open PayPal), confirmed, pending, declined, retry or unavailable.
public record PayPalStep(string State, string Message, string? OrderId = null);
