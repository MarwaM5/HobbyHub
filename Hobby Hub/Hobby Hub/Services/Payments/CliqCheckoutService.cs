using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

public class CliqCheckoutService(ApplicationDbContext database, PaidEnrollmentService reservations,
    CliqSandboxClient sandbox, ILogger<CliqCheckoutService> logger, TimeProvider timeProvider)
{
    public Task<PaymentTransaction?> FindAttemptAsync(int activityId, string accountId, CancellationToken token) =>
        (from payment in database.PaymentTransactions.AsNoTracking()
         join enrollment in database.Enrollments on payment.EnrollmentId equals enrollment.EnrollmentId
         join member in database.UserProfiles on enrollment.UserId equals member.UserId
         where enrollment.ActivityId == activityId && member.IdentityUserId == accountId &&
             payment.Purpose == "EnrollmentPayment"
         orderby payment.TransactionId descending
         select payment).FirstOrDefaultAsync(token);

    public async Task<CliqCheckoutStatus> StartAsync(int activityId, string accountId, TimeSpan holdDuration,
        CancellationToken token, bool useLocalDemo = false, DateTime? bookingPreviewTime = null)
    {
        var reservation = await reservations.ReserveAsync(activityId, accountId, holdDuration, token,
            useLocalDemo, bookingPreviewTime);
        if (reservation.State is not (PaidEnrollmentState.Reserved or PaidEnrollmentState.AlreadyPending))
        {
            return reservation.State switch
            {
                PaidEnrollmentState.AlreadyConfirmed => new("confirmed", "Your enrollment is already confirmed."),
                PaidEnrollmentState.SoldOut => new("unavailable", "This activity is sold out."),
                PaidEnrollmentState.NeedsReconciliation => new("review", "Your previous payment needs a status check before you try again."),
                _ => new("unavailable", "Booking is unavailable for this activity.")
            };
        }

        var attempt = await FindAttemptAsync(activityId, accountId, token);
        if (attempt is null || attempt.TransactionId != reservation.PaymentId)
            return new("review", "The payment attempt could not be verified.");

        if (attempt.ExecutionMode == "Demo")
            return new("pending", "Waiting for the simulated payment to complete…");

        // Claim the persisted attempt before making the request. Concurrent clicks reuse the existing attempt.
        var claimed = await database.PaymentTransactions
            .Where(payment => payment.TransactionId == attempt.TransactionId && payment.Status == "Created")
            .ExecuteUpdateAsync(update => update.SetProperty(payment => payment.Status, "Pending"), token);
        if (claimed == 0) return CurrentStatus(attempt);

        string? messageId;
        string? instructionId;
        try
        {
            using var response = await sandbox.InitiateAsync(attempt.AmountFils, Guid.Parse(attempt.PaymentRequestKey),
                CancellationToken.None);
            var root = response.RootElement;
            messageId = ReadIdentifier(root, "messageId");
            instructionId = root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("instructionsInfo", out var instructions) &&
                instructions.ValueKind == JsonValueKind.Array && instructions.GetArrayLength() == 1
                ? ReadIdentifier(instructions[0], "instructionId") : null;
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
        {
            logger.LogWarning("CliQ Sandbox initiation did not return a usable result for attempt {PaymentId}: {ErrorType}.",
                attempt.TransactionId, error.GetType().Name);
            messageId = null;
            instructionId = null;
        }

        await database.PaymentTransactions.Where(payment => payment.TransactionId == attempt.TransactionId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(payment => payment.ProviderMessageId, messageId)
                .SetProperty(payment => payment.ProviderInstructionId, instructionId)
                .SetProperty(payment => payment.Status, messageId == null ? "Unknown" : "Pending"),
                CancellationToken.None);

        return messageId is null
            ? new("review", "CliQ did not return a payment reference. Your payment status is unknown. Please do not start another payment.")
            : new("pending", "CliQ received your payment request. Your enrollment has not been confirmed.");
    }

    public async Task<CliqCheckoutStatus> CheckAsync(int activityId, string accountId, CancellationToken token,
        bool useLocalDemo = false)
    {
        var attempt = await FindAttemptAsync(activityId, accountId, token);
        if (attempt is null) return new("unavailable", "No CliQ attempt exists for this activity.");
        if (attempt.ExecutionMode == "Demo")
            return await CheckLocalDemoAsync(activityId, attempt, token);
        if (useLocalDemo)
            return new("review", "This attempt belongs to the academy sandbox and needs separate verification.");
        if (attempt.Status != "Pending" || attempt.ProviderMessageId is null) return CurrentStatus(attempt);

        try
        {
            using var response = await sandbox.GetStatusAsync(attempt.ProviderMessageId, token);
            if (ReadIdentifier(response.RootElement, "messageId") != attempt.ProviderMessageId)
                return new("pending", "CliQ status could not be matched to this payment. Check again later.");
            return new("pending", "CliQ returned a status. Your enrollment is still awaiting payment verification.");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
        {
            return new("pending", "CliQ status is temporarily unavailable. Check again later.");
        }
    }

    private async Task<CliqCheckoutStatus> CheckLocalDemoAsync(int activityId, PaymentTransaction attempt,
        CancellationToken token)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        if (await ActivitySeats.LockAsync(database, activityId, token) is null)
            return new("unavailable", "This activity is unavailable.");

        // Read the current payment state after locking the seat against other booking requests.
        var payment = await database.PaymentTransactions.SingleAsync(
            row => row.TransactionId == attempt.TransactionId, token);
        if (payment.Status == "Succeeded")
            return new("confirmed", "Simulated payment complete. Your enrollment is confirmed.");
        if (payment.Status != "Pending") return CurrentStatus(payment);

        var enrollment = await database.Enrollments.SingleAsync(row => row.EnrollmentId == payment.EnrollmentId, token);
        if (enrollment.Status != "PendingPayment" || enrollment.HoldExpiresAt is not { } deadline)
            return new("review", "The enrollment hold could not be verified.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (deadline <= now)
        {
            payment.Status = "Expired";
            enrollment.Status = "Expired";
        }
        else if (now < payment.StartedAt.AddSeconds(4))
        {
            return new("pending", "Waiting for the simulated payment to complete…");
        }
        else
        {
            payment.Status = "Succeeded";
            payment.ConfirmedAt = now;
            enrollment.Status = "Confirmed";
            enrollment.ConfirmedAt = now;
        }

        enrollment.HoldExpiresAt = null;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return payment.Status == "Succeeded"
            ? new("confirmed", "Simulated payment complete. Your enrollment is confirmed.")
            : new("unavailable", "The seat hold expired. Reload checkout to try again.");
    }

    private static CliqCheckoutStatus CurrentStatus(PaymentTransaction attempt) =>
        attempt.Status switch
        {
            "Unknown" => new("review", "The previous CliQ payment result is unknown. Please do not start another payment."),
            "Succeeded" => new("review", "A payment was recorded. Check your enrollment before trying again."),
            "Expired" or "Failed" => new("unavailable", "The previous CliQ attempt has ended. Reload the checkout to check availability."),
            _ => new("pending", "Your payment is awaiting verification.")
        };

    private static string? ReadIdentifier(JsonElement root, string property) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(property, out var field) &&
        field.ValueKind == JsonValueKind.String && field.GetString() is { Length: > 0 and <= 160 } value &&
        !string.IsNullOrWhiteSpace(value) ? value : null;
}

public record CliqCheckoutStatus(string State, string Message);
