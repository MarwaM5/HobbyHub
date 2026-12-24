using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

public class CliqCheckoutService(ApplicationDbContext database, PaidEnrollmentService reservations,
    CliqSandboxClient sandbox, ILogger<CliqCheckoutService> logger, TimeProvider timeProvider)
{
    internal static bool CanResume(PaymentTransaction payment, DateTime now) =>
        payment.ExecutionMode == "Sandbox" && payment.PaymentProvider == "JoPACC" &&
        payment.Status is "Created" or "Pending" or "Unknown" &&
        payment.ProviderMessageId is null && payment.ProviderInstructionId is null &&
        Guid.TryParse(payment.PaymentRequestKey, out _) &&
        (payment.Status == "Created" || payment.StartedAt <= now.AddSeconds(-20));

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
            return new("pending", "Waiting for the checkout preview…");

        // Claim the persisted attempt before making the request. Concurrent clicks reuse the existing attempt.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!CanResume(attempt, now)) return CurrentStatus(attempt);

        // A restarted request reuses the same gateway idempotency key and claims one retry at a time.
        var claimed = await database.PaymentTransactions
            .Where(payment => payment.TransactionId == attempt.TransactionId && payment.Status == attempt.Status &&
                payment.StartedAt == attempt.StartedAt && payment.ProviderMessageId == null &&
                payment.ProviderInstructionId == null)
            .ExecuteUpdateAsync(update => update.SetProperty(payment => payment.Status, "Pending")
                .SetProperty(payment => payment.StartedAt, now), token);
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
            ? new("review", "CliQ did not return a reference. Check the same payment again shortly.")
            : new("pending", "CliQ received your payment request. Your enrollment has not been confirmed.");
    }

    public async Task<CliqCheckoutStatus> CheckAsync(int activityId, string accountId, CancellationToken token,
        bool useLocalDemo = false, bool enableSimulation = false)
    {
        var attempt = await FindAttemptAsync(activityId, accountId, token);
        if (attempt is null) return new("unavailable", "No CliQ attempt exists for this activity.");
        if (attempt.ExecutionMode == "Demo")
            return await CheckLocalDemoAsync(activityId, attempt, token);
        if (useLocalDemo)
            return new("review", "This attempt belongs to the academy sandbox and needs separate verification.");
        if (CanResume(attempt, timeProvider.GetUtcNow().UtcDateTime))
            return new("retry", "Resume the existing CliQ Sandbox request.");
        if (attempt.Status != "Pending" || attempt.ProviderMessageId is null) return CurrentStatus(attempt);

        try
        {
            using var response = await sandbox.GetStatusAsync(attempt.ProviderMessageId, token);
            var root = response.RootElement;
            if (ReadIdentifier(root, "messageId") != attempt.ProviderMessageId ||
                !root.TryGetProperty("instructionsInfo", out var instructions) ||
                instructions.ValueKind != JsonValueKind.Array || instructions.GetArrayLength() != 1 ||
                ReadIdentifier(instructions[0], "instructionId") is not { } instructionId ||
                attempt.ProviderInstructionId is not null && instructionId != attempt.ProviderInstructionId ||
                !MatchesAttempt(instructions[0], attempt))
                return new("pending", "CliQ status could not be matched to this payment. Check again later.");

            // The first reply can miss the instruction ID. The amount and request key matched, so it is safe to save.
            if (attempt.ProviderInstructionId is null)
                await database.PaymentTransactions.Where(payment => payment.TransactionId == attempt.TransactionId &&
                        payment.ProviderInstructionId == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(payment => payment.ProviderInstructionId, instructionId), token);
            if (ReadIdentifier(root, "totalResult") != "Accepted" ||
                ReadIdentifier(instructions[0], "result") != "Accepted")
                return new("pending", "CliQ returned a status. Your enrollment is still awaiting payment verification.");

            if (enableSimulation)
                return new("simulationAvailable", "JoPACC accepted the request. Confirm your Sandbox payment below.");

            using var confirmation = await sandbox.ConfirmAsync(attempt.AmountFils,
                Guid.Parse(attempt.PaymentRequestKey), instructionId, token);
            var result = confirmation.RootElement;
            if (ReadIdentifier(result, "totalResult") == "Accepted" &&
                ReadIdentifier(result, "confirmationId") is { } confirmationId)
                return new("pending", $"JoPACC accepted the sandbox confirmation ({confirmationId}). Payment execution is still unverified.");

            return new("pending", "JoPACC returned a confirmation response. Payment execution is still unverified.");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
        {
            return new("pending", "CliQ status is temporarily unavailable. Check again later.");
        }
    }

    public async Task<CliqCheckoutStatus> SimulateApprovalAsync(int activityId, string accountId, CancellationToken token)
    {
        var attempt = await FindAttemptAsync(activityId, accountId, token);
        if (attempt is null) return new("unavailable", "No CliQ attempt exists for this activity.");
        if (attempt is { ExecutionMode: "Demo", Status: "Succeeded", PaymentProvider: "JoPACC" })
            return new("simulatedConfirmed", "Payment recorded. Your enrollment is confirmed.");
        if (attempt is not { ExecutionMode: "Sandbox", Status: "Pending" })
            return CurrentStatus(attempt);

        var status = await CheckAsync(activityId, accountId, token, enableSimulation: true);
        if (status.State != "simulationAvailable") return status;

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        if (await MemberAccountStatusService.LockAccountAsync(database, accountId, token) is not { IsDeactivated: false } ||
            await ActivitySeats.LockAsync(database, activityId, token) is not { } activity)
            return new("unavailable", "This enrollment is unavailable.");

        var payment = await database.PaymentTransactions.SingleAsync(row => row.TransactionId == attempt.TransactionId, token);
        if (payment is { ExecutionMode: "Demo", Status: "Succeeded", PaymentProvider: "JoPACC" })
            return new("simulatedConfirmed", "Payment recorded. Your enrollment is confirmed.");
        if (payment is not { ExecutionMode: "Sandbox", Status: "Pending" })
            return CurrentStatus(payment);

        var enrollment = await database.Enrollments.SingleAsync(row => row.EnrollmentId == payment.EnrollmentId, token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (enrollment.Status != "PendingPayment" || enrollment.HoldExpiresAt is not { } deadline)
            return new("unavailable", "This enrollment is unavailable.");

        // After the hold ends, someone else may have taken the seat. Check again while the activity is locked.
        if (deadline <= now)
        {
            if (!await ActivitySeats.IsBookableAsync(database, activity, now, token))
                return new("unavailable", "Your seat hold ended and booking has closed. Your enrollment was not confirmed.");

            var reserved = await ActivitySeats.Reserved(database.Enrollments, now)
                .CountAsync(row => row.ActivityId == activityId, token);
            if (reserved >= activity.Capacity)
                return new("unavailable", "Your seat hold ended and the activity is now full. Your enrollment was not confirmed.");
        }

        // Keep the seat locked here, so JoPACC never confirms a payment for a seat someone else took.
        if (payment.ProviderInstructionId is null || !await sandbox.IsConfirmationAcceptedAsync(payment.AmountFils,
                Guid.Parse(payment.PaymentRequestKey), payment.ProviderInstructionId, token))
            return new("pending", "JoPACC did not accept the confirmation. Check the same payment again shortly.");

        payment.ExecutionMode = "Demo";
        payment.Status = "Succeeded";
        payment.ConfirmedAt = now;
        enrollment.Status = "Confirmed";
        enrollment.ConfirmedAt = now;
        enrollment.HoldExpiresAt = null;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return new("simulatedConfirmed", "Payment recorded. Your enrollment is confirmed.");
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
            return new("confirmed", "Preview complete. Your enrollment is confirmed.");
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
            return new("pending", "Waiting for the checkout preview…");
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
            ? new("confirmed", "Preview complete. Your enrollment is confirmed.")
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

    internal static bool MatchesAttempt(JsonElement instruction, PaymentTransaction attempt) =>
        Guid.TryParse(attempt.PaymentRequestKey, out var attemptKey) &&
        instruction.TryGetProperty("identifications", out var identifiers) &&
        ReadIdentifier(identifiers, "endToEnd") == $"HH-{attemptKey:N}" &&
        instruction.TryGetProperty("trxAmount", out var amount) &&
        ReadIdentifier(amount, "currency") == "JOD" &&
        amount.TryGetProperty("amount", out var value) &&
        value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var amountJod) &&
        amountJod == attempt.AmountFils / 1000m;

    internal static string? ReadIdentifier(JsonElement root, string property) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(property, out var field) &&
        field.ValueKind == JsonValueKind.String && field.GetString() is { Length: > 0 and <= 160 } value &&
        !string.IsNullOrWhiteSpace(value) ? value : null;
}

public record CliqCheckoutStatus(string State, string Message);
