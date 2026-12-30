using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

public class OrganizerSettlementService(ApplicationDbContext database, ActivityPreviewClock previewClock,
    CliqSandboxClient sandbox, PayPalSandboxClient payPal, IWebHostEnvironment environment, IConfiguration configuration)
{
    private bool SandboxPayoutEnabled => environment.IsDevelopment() &&
        configuration.GetValue<bool>("CliqSandbox:EnablePaymentSimulation");

    public async Task<object> ReadAsync(CancellationToken token)
    {
        var bookings = await (from enrollment in ActivitySeats.Reserved(database.Enrollments.AsNoTracking(), DateTime.UtcNow)
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            join member in database.UserProfiles on enrollment.UserId equals member.UserId
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            orderby enrollment.EnrollmentId descending
            select new
            {
                enrollment.EnrollmentId, Hobby = hobby.Slug, enrollment.ConfirmedAt,
                enrollment.ActivityId, User = member.FullName, Activity = activity.Title,
                PriceFils = enrollment.BookedPriceFils,
                Payment = database.PaymentTransactions.Where(payment => payment.EnrollmentId == enrollment.EnrollmentId &&
                    payment.Purpose == "EnrollmentPayment").OrderByDescending(payment => payment.TransactionId)
                    .Select(payment => new { payment.AmountFils, payment.Status, payment.ExecutionMode, payment.Method,
                        payment.PaymentProvider, payment.ProviderMessageId, payment.ProviderInstructionId }).FirstOrDefault(),
                enrollment.BookedCommissionPercent
            }).ToListAsync(token);

        var paid = await ConfirmedPayments().ToListAsync(token);
        var activityIds = paid.Select(row => row.ActivityId).Distinct().ToArray();
        var activities = await (from activity in database.Activities
            join organizer in database.Organizers on activity.OrganizerId equals organizer.OrganizerId
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            where activityIds.Contains(activity.ActivityId)
            select new
            {
                activity.ActivityId, Hobby = hobby.Slug, activity.Title, Organizer = organizer.BusinessName,
                LastSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Max(session => (DateTime?)session.EndsAt),
                Request = database.ActivityRequests.Where(request => request.ActivityId == activity.ActivityId)
                    .OrderByDescending(request => request.RequestId).FirstOrDefault(),
                OrganizerAccount = organizer,
                Payout = database.OrganizerPayouts.SingleOrDefault(payout => payout.ActivityId == activity.ActivityId),
                Receipt = (from payout in database.OrganizerPayouts
                           join payment in database.PaymentTransactions on payout.PayoutId equals payment.PayoutId
                           where payout.ActivityId == activity.ActivityId && payment.Status == "Succeeded"
                           select new { payment.TransferReference, payment.ExecutionMode, payment.PaymentProvider }).FirstOrDefault()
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
            var simulated = IsSimulated(activity.Receipt?.ExecutionMode, payments);
            var included = IncludeForSettlement(payments, simulated,
                activity.Payout is { Status: "Paid" } payout ? settledBookings[payout.PayoutId] : null);
            var gross = included.Sum(row => row.AmountFils);
            var commission = included.Sum(row => Commission(row.AmountFils, row.Percent));
            var organizer = activity.OrganizerAccount;
            var request = activity.Request;
            var saved = activity.Payout;
            var settled = saved?.Status == "Paid";
            var recipient = new
            {
                Name = settled ? saved!.RecipientName : request?.PayoutAccountName ?? (organizer.IdentityUserId == null ? organizer.PayoutAccountName : null),
                Method = settled ? saved!.TransferMethod.ToLowerInvariant() : "cliq",
                Provider = settled ? saved!.ReceivingProvider : request?.PayoutProvider ?? (organizer.IdentityUserId == null ? organizer.PayoutProvider : null),
                Identifier = settled ? saved!.RecipientAccountNumber :
                    request?.PayoutMethod == "CliQ" ? request.PayoutAccountNumber :
                    organizer.IdentityUserId == null && request?.PayoutMethod is null && organizer.PayoutMethod == "CliQ" ? organizer.PayoutAccountNumber : null
            };
            return new
            {
                PortalRecipient = organizer.IdentityUserId != null,
                RecipientReady = !string.IsNullOrWhiteSpace(recipient.Name) && !string.IsNullOrWhiteSpace(recipient.Provider) &&
                    (simulated && SandboxPayoutEnabled
                        ? ActivitySubmissionRules.JordanianIban(recipient.Identifier) is not null
                        : !string.IsNullOrWhiteSpace(recipient.Identifier)),
                Id = activity.ActivityId, request?.RequestId, activity.Hobby, Bookings = included.Count(), activity.LastSession, activity.Title, activity.Organizer, Recipient = recipient,
                Status = settled ? "paidOut" : "pending", Simulated = simulated,
                ChangedAt = LastChange(saved, payments),
                SandboxPayout = !settled && simulated && SandboxPayoutEnabled,
                PayPal = !settled && simulated && payPal.Enabled,
                PayableUsd = PayPalSandboxClient.UsdText(settled ? saved!.AmountFils : gross - commission),
                UsdPerJod = PayPalSandboxClient.UsdPerJod,
                PayoutProvider = activity.Receipt?.PaymentProvider,
                Ready = activity.LastSession is { } end &&
                    end <= (simulated ? previewClock.UtcNow : DateTime.UtcNow) && gross > commission,
                GrossFils = gross, CommissionFils = commission, PayableFils = settled ? saved!.AmountFils : gross - commission,
                TransferReference = activity.Receipt?.TransferReference, TransferDate = saved?.PaidAt is { } date ? AmmanDate(date) : (DateOnly?)null,
                RecipientSnapshot = recipient
            };
        // What HobbyHub can pay now comes first, then the newest booking or payment.
        }).OrderByDescending(item => item.Status == "pending" && item.Ready).ThenByDescending(item => item.ChangedAt).ToArray();
        return new { Bookings = bookings, Settlements = settlements };
    }

    public async Task<IReadOnlyList<OrganizerProceeds>> ReadOrganizerProceedsAsync(
        int organizerId, CancellationToken token)
    {
        var owned = database.Activities.AsNoTracking().Where(activity => activity.OrganizerId == organizerId);
        var payments = await ConfirmedPayments().Where(payment =>
            owned.Any(activity => activity.ActivityId == payment.ActivityId)).ToListAsync(token);
        if (payments.Count == 0) return [];

        var byActivity = payments.ToLookup(payment => payment.ActivityId);
        var ids = byActivity.Select(group => group.Key).ToArray();
        var activities = await owned.Where(activity => ids.Contains(activity.ActivityId))
            .Select(activity => new
            {
                activity.ActivityId,
                activity.Title,
                LastSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Max(session => (DateTime?)session.EndsAt),
                Payout = database.OrganizerPayouts.FirstOrDefault(payout =>
                    payout.ActivityId == activity.ActivityId && payout.Status == "Paid"),
                Receipt = (from payout in database.OrganizerPayouts
                           join payment in database.PaymentTransactions on payout.PayoutId equals payment.PayoutId
                           where payout.ActivityId == activity.ActivityId && payout.Status == "Paid" &&
                               payment.Purpose == "OrganizerPayout" && payment.Status == "Succeeded"
                           select new { payment.ExecutionMode, payment.PaymentProvider,
                               Reference = payment.TransferReference ?? payment.ProviderInstructionId }).FirstOrDefault()
            }).ToListAsync(token);
        var payoutIds = activities.Where(activity => activity.Payout is not null)
            .Select(activity => activity.Payout!.PayoutId).ToArray();
        var settledBookings = (await database.OrganizerPayoutEnrollments.AsNoTracking()
            .Where(link => payoutIds.Contains(link.PayoutId)).ToListAsync(token))
            .ToLookup(link => link.PayoutId, link => link.EnrollmentId);

        var now = DateTime.UtcNow;
        // The newest booking or payment comes first.
        return activities.OrderByDescending(activity => LastChange(activity.Payout, byActivity[activity.ActivityId])).Select(activity =>
        {
            var bookings = byActivity[activity.ActivityId];
            var test = IsSimulated(activity.Receipt?.ExecutionMode, bookings);
            var payout = activity.Payout;
            var included = IncludeForSettlement(bookings, test,
                payout is null ? null : settledBookings[payout.PayoutId]).ToArray();
            var gross = included.Sum(booking => booking.AmountFils);
            var commission = included.Sum(booking => Commission(booking.AmountFils, booking.Percent));
            return new OrganizerProceeds(activity.ActivityId, activity.Title, included.Length, gross, commission,
                payout?.AmountFils ?? gross - commission, activity.LastSession,
                activity.LastSession is { } end && end <= (test ? previewClock.UtcNow : now),
                payout?.PaidAt is { } paidAt ? AmmanDate(paidAt) : null, test, payout is not null,
                activity.Receipt?.Reference, activity.Receipt?.PaymentProvider ?? payout?.ReceivingProvider);
        }).ToArray();
    }

    private static DateTime LastChange(OrganizerPayout? payout, IEnumerable<BookingPayment> payments) =>
        payout is { Status: "Paid" } ? payout.CreatedAt : payments.Max(payment => payment.BookedAt);

    private static bool IsSimulated(string? receiptMode, IEnumerable<BookingPayment> payments) =>
        receiptMode is null ? !payments.Any(payment => payment.Mode == "External") : receiptMode != "External";

    private static IEnumerable<BookingPayment> IncludeForSettlement(IEnumerable<BookingPayment> payments,
        bool simulated, IEnumerable<int>? settledEnrollmentIds) =>
        settledEnrollmentIds is not null ? payments.Where(payment => settledEnrollmentIds.Contains(payment.EnrollmentId)) :
        simulated ? payments : payments.Where(payment => payment.Mode == "External");

    public async Task<DashboardSettlementTotals> ReadDashboardTotalsAsync(CancellationToken token)
    {
        // Bookings are paid through CliQ Sandbox, so these totals include test payments. The dashboard labels them.
        var payments = await ConfirmedPayments().ToListAsync(token);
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
        var now = previewClock.UtcNow;
        var ready = 0;
        long outstanding = 0;
        foreach (var activity in unsettledActivities)
        {
            var share = paymentsByActivity[activity.ActivityId]
                .Sum(payment => payment.AmountFils - Commission(payment.AmountFils, payment.Percent));
            outstanding += share;
            if (share > 0 && activity.LastSession is { } last && last <= now) ready++;
        }

        var paidToOrganizers = await database.OrganizerPayouts.Where(payout => payout.Status == "Paid")
            .SumAsync(payout => payout.AmountFils, token);
        return new DashboardSettlementTotals(payments.Sum(payment => payment.AmountFils), payments.Count,
            payments.Sum(payment => Commission(payment.AmountFils, payment.Percent)), paidToOrganizers, outstanding, ready);
    }

    internal async Task<bool> IsPlatformIbanAsync(string identifier, int? requestId, CancellationToken token)
    {
        var iban = ActivitySubmissionRules.JordanianIban(identifier);
        if (iban is null) return false;
        var platformAccount = await database.PlatformSettings.Select(settings => settings.ReceivingAccountNumber)
            .FirstOrDefaultAsync(token);
        if (iban == ActivitySubmissionRules.JordanianIban(platformAccount)) return true;
        if (requestId is null) return false;
        var feeAccounts = await database.ActivityOffers.Where(offer => offer.RequestId == requestId &&
            (offer.ListingFeeFils > 0 || offer.HomepageFeeFils > 0))
            .Select(offer => offer.ReceivingAccountNumber).ToListAsync(token);
        return feeAccounts.Any(account => iban == ActivitySubmissionRules.JordanianIban(account));
    }

    public Task<string?> RecordAsync(int activityId, string? accountId, SettlementTransfer form, CancellationToken token) =>
        RecordAsync(activityId, accountId, form, null, null, token);

    private async Task<string?> RecordAsync(int activityId, string? accountId, SettlementTransfer form,
        SandboxPayout? verified, SentPayPal? sent, CancellationToken token)
    {
        var byPayPal = form.Method == "paypal";
        var name = form.Name?.Trim() ?? "";
        var provider = byPayPal ? "PayPal" : form.Provider?.Trim() ?? "";
        var identifier = ActivitySubmissionRules.JordanianIban(form.Identifier) ?? form.Identifier?.Trim() ?? "";
        var reference = form.Reference?.Trim() ?? "";
        var simulated = form.Mode == "preview" && previewClock.CanPreview;
        if (!simulated && form.Mode != "external") return "Choose how to pay.";
        var now = simulated ? previewClock.UtcNow : DateTime.UtcNow;
        if (!form.CheckedWithOrganizer || !form.ConfirmedReview ||
            !simulated && (!form.ExternalTransferCompleted || form.PaidOn is null ||
                form.PaidOn > AmmanDate(now) || reference.Length is < 3 or > 100) ||
            name.Length > 120 || provider.Length > 100 || (form.Notes?.Length ?? 0) > 500)
            return "Check the transfer, then enter its date and number.";
        if (byPayPal && (!simulated || !payPal.Enabled)) return "PayPal pays only test bookings. Record this transfer another way.";
        var accountError = byPayPal ? CheckPayPalEmail(identifier)
            : ActivitySubmissionRules.ValidateReceivingDetails(name, provider, "cliq", identifier);
        if (accountError is not null) return accountError;

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var activity = await ActivitySeats.LockAsync(database, activityId, token);
        if (activity?.OrganizerId is null) return "The organizer of this activity was not found.";
        var organizer = await database.Organizers.AsNoTracking()
            .SingleAsync(owner => owner.OrganizerId == activity.OrganizerId, token);
        var request = await database.ActivityRequests.AsNoTracking().Where(row => row.ActivityId == activityId)
            .OrderByDescending(row => row.RequestId).FirstOrDefaultAsync(token);
        if (byPayPal) name = organizer.BusinessName;
        else if (organizer.IdentityUserId is not null &&
            (!organizer.IsActive || request?.PayoutMethod != "CliQ" || name != request.PayoutAccountName?.Trim() ||
             provider != request.PayoutProvider?.Trim() || identifier !=
                 (ActivitySubmissionRules.JordanianIban(request.PayoutAccountNumber) ?? request.PayoutAccountNumber?.Trim())))
            return "Use the account the organizer saved for this activity. They can change it on their activity page.";

        if (await IsPlatformIbanAsync(identifier, request?.RequestId, token))
            return "This IBAN belongs to HobbyHub. Use the organizer’s own IBAN.";

        var finalSession = await database.ActivitySessions.Where(session => session.ActivityId == activityId)
            .MaxAsync(session => (DateTime?)session.EndsAt, token);
        if (finalSession is not { } ended || ended > now || !simulated && form.PaidOn < AmmanDate(ended))
            return "Record the transfer after the final session ends.";
        if (await database.OrganizerPayouts.AnyAsync(row => row.ActivityId == activityId, token))
            return "This activity was already paid.";

        var activityPayments = await ConfirmedPayments().Where(row => row.ActivityId == activityId).ToListAsync(token);
        if (simulated && activityPayments.Any(row => row.Mode == "External"))
            return "Check the booking payments before you pay the organizer.";
        var payments = activityPayments.Where(row => simulated ? row.Mode != "External" : row.Mode == "External").ToList();
        var payable = payments.Sum(row => row.AmountFils - Commission(row.AmountFils, row.Percent));
        if (payable <= 0 || payable != form.ExpectedAmountFils)
            return "The eligible total changed. Reload and review the payout.";

        var adminId = await database.UserProfiles.Where(row => row.IdentityUserId == accountId)
            .Select(row => (int?)row.UserId).SingleOrDefaultAsync(token);
        if (adminId is null) return "Your administrator account was not found. Log in again.";

        if (byPayPal && sent is null)
        {
            await transaction.DisposeAsync();
            var firstBooking = payments.OrderBy(row => row.EnrollmentId).First();
            return await SendByPayPalAsync(activityId, accountId, form, identifier, firstBooking.RequestKey, payable);
        }
        if (sent is not null && sent.AmountFils != payable)
            return "PayPal sent the money, but the bookings changed. Check this payment in PayPal before you do anything else.";

        var sandboxBooking = !byPayPal && simulated && SandboxPayoutEnabled ? payments
            .OrderBy(row => row.EnrollmentId).FirstOrDefault() : null;
        if (!byPayPal && simulated && !SandboxPayoutEnabled && payments.Any(row => row.Provider == "JoPACC"))
            return "Test payments by CliQ are turned off.";
        if (sandboxBooking is not null)
        {
            if (ActivitySubmissionRules.JordanianIban(identifier) is null)
                return "Enter the organizer’s test IBAN.";
            if (verified is null)
            {
                // Release the seat lock while waiting for JoPACC, then recheck settlement eligibility.
                await transaction.DisposeAsync();
                verified = await VerifySandboxPayoutAsync(sandboxBooking.RequestKey, identifier, payable, token);
                return verified is null
                    ? "JoPACC did not verify the sandbox payout amount and recipient. No settlement was recorded."
                    : await RecordAsync(activityId, accountId, form, verified, null, token);
            }
            if (verified.AmountFils != payable || verified.BookingKey != sandboxBooking.RequestKey)
                return "The eligible bookings changed. Review the payout before recording it.";
        }
        else if (verified is not null)
            return "The eligible bookings changed. Review the payout before recording it.";

        var paidAt = simulated ? now : ActivitySubmissionRules.ToUtc(form.PaidOn!.Value.ToDateTime(TimeOnly.MinValue));
        var payout = new OrganizerPayout
        {
            ActivityId = activityId, RecipientName = name, ReceivingProvider = provider,
            TransferMethod = byPayPal ? "PayPal" : "CliQ",
            RecipientAccountNumber = identifier, Status = "Paid", AmountFils = payable, CreatedByUserId = adminId.Value,
            CreatedAt = DateTime.UtcNow, PaidAt = paidAt, Notes = form.Notes?.Trim()
        };
        database.OrganizerPayouts.Add(payout);
        await database.SaveChangesAsync(token);
        database.OrganizerPayoutEnrollments.AddRange(payments.Select(row =>
            new OrganizerPayoutEnrollment { PayoutId = payout.PayoutId, EnrollmentId = row.EnrollmentId }));
        database.PaymentTransactions.Add(new PaymentTransaction
        {
            Purpose = "OrganizerPayout", PayoutId = payout.PayoutId, Method = payout.TransferMethod,
            ExecutionMode = byPayPal ? "Sandbox" : simulated ? "Demo" : "External",
            Status = "Succeeded", AmountFils = payable, PaymentRequestKey = $"organizer-payout-{activityId}",
            StartedAt = paidAt, ConfirmedAt = paidAt,
            PaymentProvider = byPayPal ? "PayPal" : verified is null ? null : "JoPACC",
            ProviderMessageId = verified?.MessageId ?? sent?.BatchId, ProviderInstructionId = verified?.InstructionId ?? sent?.ItemId,
            TransferReference = verified?.MessageId ?? sent?.ItemId ?? (simulated ? $"LOCAL-PAYOUT-{activityId}" : reference)
        });
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    // PayPal sends the money outside the seat lock. Then the same checks run again before the payout is saved.
    private async Task<string?> SendByPayPalAsync(int activityId, string? accountId, SettlementTransfer form,
        string email, string bookingKey, long payable)
    {
        // The same booking and email always give the same key, so pressing Pay twice sends the money once.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{bookingKey}|{email.ToLowerInvariant()}"));
        var requestKey = $"HH-{Convert.ToHexString(hash)[..32]}";
        try
        {
            var batchId = await payPal.SendPayoutAsync(payable, email, requestKey);
            var result = await payPal.GetPayoutAsync(batchId);
            // PayPal often needs more than ten seconds, so the page waits up to half a minute.
            for (var tries = 0; tries < 15 && result.Status == "PENDING"; tries++)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
                result = await payPal.GetPayoutAsync(batchId);
            }

            if (result.Status == "SUCCESS" && result.ItemId is not null && result.Currency == "USD" &&
                result.Amount == PayPalSandboxClient.ToUsd(payable) &&
                string.Equals(result.Receiver, email, StringComparison.OrdinalIgnoreCase))
                return await RecordAsync(activityId, accountId, form, null, new(payable, batchId, result.ItemId), CancellationToken.None);

            if (result.Status == "UNCLAIMED")
            {
                // Nobody owns this email in PayPal. Take the money back before the administrator tries another one.
                return !await TakeBackAsync(result.ItemId!)
                    ? "This email has no PayPal account. Wait a minute, then press Pay again with the same email, so the money comes back to HobbyHub."
                    : "This email has no PayPal account. The money came back to HobbyHub. Check the email and try again.";
            }
            return result.Status is "PENDING" or "ONHOLD" or "SUCCESS"
                ? "PayPal is still sending this payment. Press Pay again in a minute with the same email. It is sent only once."
                : "PayPal didn’t send this payment. Check the email of the organizer’s PayPal account.";
        }
        catch (PayPalException error)
        {
            return error.Issue switch
            {
                "AUTHORIZATION_ERROR" or "NOT_AUTHORIZED" => "PayPal payouts are not turned on for HobbyHub’s PayPal account.",
                "INSUFFICIENT_FUNDS" => "HobbyHub’s PayPal account doesn’t have enough money for this payment.",
                _ => "PayPal didn’t finish this payment. Press Pay again with the same email. It is sent only once."
            };
        }
    }

    // PayPal gives the money back only after it finished the whole batch, so the request is repeated for a short time.
    private async Task<bool> TakeBackAsync(string itemId)
    {
        for (var tries = 0; tries < 6; tries++)
        {
            try
            {
                await payPal.CancelPayoutAsync(itemId);
                return true;
            }
            catch (PayPalException error) when (error.Issue == "BATCH_NOT_COMPLETED")
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
        return false;
    }

    private static string? CheckPayPalEmail(string email) =>
        email.Length <= 100 && MailAddress.TryCreate(email, out var address) && address.Address == email
            ? null : "Write the email of the organizer’s PayPal account.";

    private sealed record SentPayPal(long AmountFils, string BatchId, string ItemId);

    private async Task<SandboxPayout?> VerifySandboxPayoutAsync(
        string bookingKey, string iban, long amountFils, CancellationToken token)
    {
        if (!Guid.TryParse(bookingKey, out var bookingAttempt)) return null;
        // Retain a distinct, stable request key if the administrator retries this payout.
        var bytes = bookingAttempt.ToByteArray();
        bytes[0] ^= 0x40;
        var payoutKey = new Guid(bytes);
        try
        {
            using var initiation = await sandbox.InitiateAsync(amountFils, payoutKey, token, iban);
            var messageId = initiation.RootElement.GetProperty("messageId").GetString();
            var instructionId = initiation.RootElement.GetProperty("instructionsInfo")[0].GetProperty("instructionId").GetString();
            if (messageId is not { Length: > 0 and <= 100 } || instructionId is not { Length: > 0 and <= 160 })
                return null;

            using var status = await sandbox.GetStatusAsync(messageId, token);
            var root = status.RootElement;
            var instruction = root.GetProperty("instructionsInfo")[0];
            var amount = instruction.GetProperty("trxAmount");
            if (root.GetProperty("messageId").GetString() != messageId ||
                root.GetProperty("totalResult").GetString() != "Accepted" ||
                instruction.GetProperty("result").GetString() != "Accepted" ||
                instruction.GetProperty("instructionId").GetString() != instructionId ||
                instruction.GetProperty("identifications").GetProperty("endToEnd").GetString() != $"HH-{payoutKey:N}" ||
                amount.GetProperty("currency").GetString() != "JOD" || amount.GetProperty("amount").GetDecimal() != amountFils / 1000m)
                return null;

            var matched = instruction.GetProperty("accounts").EnumerateArray().Any(account =>
                account.GetProperty("accountType").GetString() == "cdtrAcct" &&
                account.GetProperty("mainRoute").GetProperty("schema").GetString() == "IBAN" &&
                account.GetProperty("mainRoute").GetProperty("address").GetString() == iban);
            return matched && await sandbox.IsConfirmationAcceptedAsync(amountFils, payoutKey, instructionId, token)
                ? new(bookingKey, amountFils, messageId, instructionId) : null;
        }
        catch (Exception error) when (error is HttpRequestException or JsonException or
            InvalidOperationException or KeyNotFoundException or FormatException or IndexOutOfRangeException ||
            error is OperationCanceledException && !token.IsCancellationRequested)
        {
            return null;
        }
    }

    private sealed record SandboxPayout(string BookingKey, long AmountFils, string MessageId, string InstructionId);

    private IQueryable<BookingPayment> ConfirmedPayments() =>
        from payment in database.PaymentTransactions.AsNoTracking()
        join enrollment in database.Enrollments on payment.EnrollmentId equals enrollment.EnrollmentId
        where payment.Purpose == "EnrollmentPayment" && payment.Status == "Succeeded" &&
            enrollment.Status == "Confirmed" && payment.AmountFils == enrollment.BookedPriceFils
        select new BookingPayment
        {
            ActivityId = enrollment.ActivityId, EnrollmentId = enrollment.EnrollmentId,
            AmountFils = payment.AmountFils, Percent = enrollment.BookedCommissionPercent, Mode = payment.ExecutionMode,
            Provider = payment.PaymentProvider, RequestKey = payment.PaymentRequestKey,
            BookedAt = enrollment.ConfirmedAt ?? enrollment.CreatedAt
        };

    internal static long Commission(long fils, decimal percent) =>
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
        public string? Provider { get; init; }
        public string RequestKey { get; init; } = "";
        public DateTime BookedAt { get; init; }
    }
}

public record OrganizerProceeds(int ActivityId, string Title, int PaidBookings, long GrossFils, long CommissionFils,
    long ShareFils, DateTime? LastSession, bool ActivityFinished, DateOnly? PaidOn, bool Test, bool Recorded,
    string? Reference, string? Provider)
{
    public string StatusLabel => Recorded ? (Test ? "Settlement recorded" : "Transfer recorded") :
        ShareFils <= 0 ? "No transfer due" : ActivityFinished ? "Awaiting settlement" : "Available after the final session";
}

public record DashboardSettlementTotals(long GrossFils, int PaidBookings, long CommissionFils, long PaidToOrganizersFils,
    long OutstandingFils, int Ready);

public record SettlementTransfer(string? Mode, string? Name, string? Provider, string? Identifier, bool CheckedWithOrganizer,
    bool ConfirmedReview, bool ExternalTransferCompleted, DateOnly? PaidOn, string? Reference,
    long ExpectedAmountFils, string? Notes, string? Method = null);
