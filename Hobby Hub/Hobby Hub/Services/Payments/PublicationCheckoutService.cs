using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Microsoft.EntityFrameworkCore;
using static Hobby_Hub.Services.Payments.CliqCheckoutService;

namespace Hobby_Hub.Services.Payments;

public class PublicationCheckoutService(ApplicationDbContext database, CliqSandboxClient sandbox,
    IWebHostEnvironment environment, IConfiguration configuration, ILogger<PublicationCheckoutService> logger)
{
    public bool Enabled => environment.IsDevelopment() &&
        configuration.GetValue<bool>("CliqSandbox:EnablePaymentSimulation");

    public bool CanStart(ActivityOffer offer) => Enabled && RecipientIban(offer) is not null;

    // JoPACC returned no reference, so the organizer can send the same attempt again.
    public bool CanResumePayment(ActivityOffer offer, PaymentTransaction? payment) =>
        CanStart(offer) && payment is not null && CanResume(payment, DateTime.MaxValue);

    // A message ID is enough to ask JoPACC about the payment, even if its first reply was incomplete.
    public static bool HasStatusReference(PaymentTransaction? payment) => payment is
        { Method: "CliQ", ExecutionMode: "Sandbox", Status: "Pending" or "Unknown", ProviderMessageId: not null };

    private static string? RecipientIban(ActivityOffer offer) =>
        offer.ReceivingMethod == "CliQ" ? ActivitySubmissionRules.JordanianIban(offer.ReceivingAccountNumber) : null;

    public async Task<string> StartAsync(int id, int organizerId, int offerId, CancellationToken token)
    {
        if (!Enabled) return "Paying by CliQ is not available now.";
        PaymentTransaction payment;
        string recipient;
        await using (var transaction = await database.Database.BeginTransactionAsync(token))
        {
            var current = await LockCurrentOfferAsync(id, organizerId, offerId, token);
            if (current is null) return "This offer can no longer be paid.";
            var (_, offer) = current.Value;
            if (RecipientIban(offer) is not { } iban)
                return "This offer needs HobbyHub’s test IBAN.";
            recipient = iban;

            var invoice = await FindInvoiceAsync(offerId, token);
            if (invoice is null)
            {
                invoice = ActivityPublicationService.CreateInvoice(offer);
                database.Invoices.Add(invoice);
                await database.SaveChangesAsync(token);
            }
            if (invoice.Status != "Issued") return "This bill can no longer be paid.";
            var existing = await FindPaymentAsync(invoice.InvoiceId, token);
            if (PayPalCheckoutService.IsUnfinished(existing)) Close(existing!, "CliQ");
            if (existing is null or { Status: "Expired" })
            {
                payment = new PaymentTransaction
                {
                    InvoiceId = invoice.InvoiceId,
                    Purpose = "PublicationPayment",
                    AmountFils = invoice.ListingChargeFils + invoice.HomepageChargeFils,
                    Method = "CliQ",
                    PaymentProvider = "JoPACC",
                    ExecutionMode = "Sandbox",
                    Status = "Pending",
                    PaymentRequestKey = Guid.NewGuid().ToString(),
                    StartedAt = DateTime.UtcNow
                };
                database.PaymentTransactions.Add(payment);
            }
            else if (CanResume(existing, DateTime.UtcNow))
            {
                // Keep the same row and request key, so JoPACC can recognize a repeated request.
                payment = existing;
                payment.Status = "Pending";
                payment.StartedAt = DateTime.UtcNow;
            }
            else
            {
                return CanResumePayment(offer, existing)
                    ? "The last request was sent a moment ago. Wait 20 seconds, then resume the same payment."
                    : "You already started this payment. Check it below.";
            }
            await database.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }

        try
        {
            using var response = await sandbox.InitiateAsync(payment.AmountFils, Guid.Parse(payment.PaymentRequestKey),
                CancellationToken.None, recipient, "HobbyHub publication fees");
            var root = response.RootElement;
            payment.ProviderMessageId = ReadIdentifier(root, "messageId");
            payment.ProviderInstructionId = ReadInstruction(root, out var instruction)
                ? ReadIdentifier(instruction, "instructionId") : null;
            if (ReadIdentifier(root, "totalResult") == "Rejected" || ReadIdentifier(instruction, "result") == "Rejected")
                payment.Status = "Failed";
            else if (payment.ProviderMessageId is null || payment.ProviderInstructionId is null)
                payment.Status = "Unknown";
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
        {
            payment.Status = "Unknown";
            logger.LogWarning("JoPACC initiation did not return a usable result for publication payment {Id}.",
                payment.TransactionId);
        }

        await database.SaveChangesAsync(CancellationToken.None);
        if (CanResume(payment, DateTime.MaxValue))
            return "CliQ didn’t answer in time. Wait 20 seconds, then continue the same payment.";
        return payment.Status switch
        {
            "Pending" => "The payment request was sent to CliQ. Check it below.",
            "Failed" => "CliQ refused the payment request.",
            _ when HasStatusReference(payment) => "CliQ’s answer was not complete. Check the payment below.",
            _ => "CliQ did not send a payment number. Write to HobbyHub before you try again."
        };
    }

    public async Task<CliqCheckoutStatus> CheckAsync(int id, int organizerId, int offerId, CancellationToken token)
    {
        if (!Enabled) return new("unavailable", "Paying by CliQ is not available now.");
        var offer = await CurrentOfferAsync(id, organizerId, offerId, token);
        var invoice = offer is null ? null : await FindInvoiceAsync(offer.OfferId, token);
        var payment = invoice is null ? null : await FindPaymentAsync(invoice.InvoiceId, token);
        if (offer is null || payment?.ProviderMessageId is null || !HasStatusReference(payment))
            return new("unavailable", "There is no unfinished payment to check.");

        try
        {
            using var response = await sandbox.GetStatusAsync(payment.ProviderMessageId, token);
            var root = response.RootElement;
            if (!ReadInstruction(root, out var instruction) ||
                ReadIdentifier(root, "messageId") != payment.ProviderMessageId ||
                ReadIdentifier(instruction, "instructionId") is not { } instructionId ||
                payment.ProviderInstructionId is not null && instructionId != payment.ProviderInstructionId ||
                !MatchesAttempt(instruction, payment) || !MatchesRecipient(instruction, RecipientIban(offer)))
                return new("pending", "CliQ’s answer doesn’t match this fee.");
            if (ReadIdentifier(root, "totalResult") != "Accepted" || ReadIdentifier(instruction, "result") != "Accepted")
                return new("pending", "CliQ has not accepted this payment.");

            // The amount, request key and recipient matched, so the missing instruction ID is safe to save.
            if (payment.ProviderInstructionId is null)
            {
                await database.PaymentTransactions.Where(row => row.TransactionId == payment.TransactionId &&
                        row.ProviderInstructionId == null && (row.Status == "Pending" || row.Status == "Unknown"))
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.ProviderInstructionId, instructionId)
                        .SetProperty(row => row.Status, "Pending"), token);
                await database.Entry(payment).ReloadAsync(token);
            }
            return new("simulationAvailable", "CliQ accepted the request. You can confirm the payment below.");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
        {
            return new("pending", "CliQ isn’t answering right now. Check again later.");
        }
    }

    public async Task<string> SimulateAsync(int id, int organizerId, int offerId, CancellationToken token)
    {
        var status = await CheckAsync(id, organizerId, offerId, token);
        if (status.State != "simulationAvailable") return status.Message;

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var current = await LockCurrentOfferAsync(id, organizerId, offerId, token);
        if (current is null) return "This offer can no longer be paid.";
        var (request, _) = current.Value;
        var invoice = await FindInvoiceAsync(offerId, token);
        var payment = invoice is null ? null : await FindPaymentAsync(invoice.InvoiceId, token);
        if (invoice is not { Status: "Issued" } || payment is not { Method: "CliQ", Status: "Pending", ExecutionMode: "Sandbox" })
            return "This bill is already closed.";

        if (payment.ProviderInstructionId is null || !await sandbox.IsConfirmationAcceptedAsync(payment.AmountFils,
                Guid.Parse(payment.PaymentRequestKey), payment.ProviderInstructionId, token))
            return "CliQ did not accept the confirmation. Check this payment again in a moment.";

        payment.ExecutionMode = "Demo";
        payment.Status = "Succeeded";
        payment.ConfirmedAt = DateTime.UtcNow;
        invoice.Status = "Paid";
        request.ReviewStatus = "ReadyToPublish";
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return "Payment recorded. HobbyHub can now publish your activity.";
    }

    // The organizer chose the other way to pay. Only our server finishes a payment, so a closed one is never charged later.
    internal static void Close(PaymentTransaction payment, string newMethod)
    {
        payment.Status = "Expired";
        payment.FailureReason = $"The organizer chose to pay by {newMethod}.";
    }

    // Nothing closes automatically. The admin first checks that HobbyHub did not receive the money.
    public async Task<string?> CloseExpiredAsync(int id, int offerId, bool confirmed, CancellationToken token)
    {
        if (!confirmed) return "Confirm that HobbyHub did not receive this payment.";
        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var request = await LockRequestAsync(id, token);
        var offer = await database.ActivityOffers.AsNoTracking().Where(item => item.RequestId == id)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(token);
        var now = DateTime.UtcNow;
        if (request?.ReviewStatus != "AwaitingFees" || offer?.OfferId != offerId ||
            !ActivityOfferService.HasExpired(offer.PublishAt, now))
            return "You can close only an unpaid payment of an expired offer.";

        var invoice = await FindInvoiceAsync(offerId, token);
        var payment = invoice is null ? null : await FindPaymentAsync(invoice.InvoiceId, token);
        if (invoice?.Status != "Issued" || payment is not { ExecutionMode: "Sandbox", Status: "Created" or "Pending" or "Unknown" })
            return "This fee has no unfinished payment.";
        if (payment.StartedAt > now.AddSeconds(-20))
            return "The last request was sent a moment ago. Wait 20 seconds, then try again.";

        payment.Status = "Expired";
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return null;
    }

    private Task<ActivityRequest?> LockRequestAsync(int id, CancellationToken token) =>
        database.ActivityRequests
            .FromSqlInterpolated($"SELECT * FROM dbo.ActivityRequests WITH (ROWLOCK, XLOCK) WHERE RequestId = {id}")
            .SingleOrDefaultAsync(token);

    internal async Task<(ActivityRequest Request, ActivityOffer Offer)?> LockCurrentOfferAsync(
        int id, int organizerId, int offerId, CancellationToken token)
    {
        var request = await LockRequestAsync(id, token);
        if (request?.ReviewStatus != "AwaitingFees") return null;
        var offer = await CurrentOfferAsync(id, organizerId, offerId, token);
        return offer is null ? null : (request, offer);
    }

    private async Task<ActivityOffer?> CurrentOfferAsync(int id, int organizerId, int offerId, CancellationToken token)
    {
        var offer = await (from request in database.ActivityRequests
            join activity in database.Activities on request.ActivityId equals activity.ActivityId
            join owner in database.Organizers on activity.OrganizerId equals owner.OrganizerId
            join version in database.ActivityOffers on request.RequestId equals version.RequestId
            where request.RequestId == id && request.ReviewStatus == "AwaitingFees" &&
                owner.OrganizerId == organizerId && owner.IsActive
            orderby version.VersionNumber descending
            select version).AsNoTracking().FirstOrDefaultAsync(token);
        return offer is not null && offer.OfferId == offerId && offer.ReplyDecision == "Accepted" &&
            offer.RepliedAt is not null && offer.ListingFeeFils + offer.HomepageFeeFils > 0 &&
            !ActivityOfferService.HasExpired(offer.PublishAt, DateTime.UtcNow) ? offer : null;
    }

    internal Task<Invoice?> FindInvoiceAsync(int offerId, CancellationToken token) =>
        database.Invoices.SingleOrDefaultAsync(invoice => invoice.OfferId == offerId, token);

    internal Task<PaymentTransaction?> FindPaymentAsync(int invoiceId, CancellationToken token) =>
        database.PaymentTransactions.OrderByDescending(payment => payment.TransactionId).FirstOrDefaultAsync(
            payment => payment.InvoiceId == invoiceId && payment.Purpose == "PublicationPayment", token);

    private static bool ReadInstruction(JsonElement root, out JsonElement instruction)
    {
        instruction = default;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("instructionsInfo", out var instructions) ||
            instructions.ValueKind != JsonValueKind.Array || instructions.GetArrayLength() != 1 ||
            instructions[0].ValueKind != JsonValueKind.Object) return false;
        instruction = instructions[0];
        return true;
    }

    private static bool MatchesRecipient(JsonElement instruction, string? iban) =>
        iban is not null && instruction.TryGetProperty("accounts", out var accounts) &&
        accounts.ValueKind == JsonValueKind.Array && accounts.EnumerateArray().Any(account =>
            ReadIdentifier(account, "accountType") == "cdtrAcct" &&
            account.TryGetProperty("mainRoute", out var route) &&
            ReadIdentifier(route, "schema") == "IBAN" && ReadIdentifier(route, "address") == iban);
}
