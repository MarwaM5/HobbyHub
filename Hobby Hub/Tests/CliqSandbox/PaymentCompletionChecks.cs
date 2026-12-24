using System.Net;
using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

// Covers an incomplete JoPACC reply, a refused confirmation, and closing an unpaid attempt after the offer expires.
internal sealed class PaymentCompletionChecks(DbContextOptions<ApplicationDbContext> options, Activity template, UserProfile admin)
{
    public static async Task RunAsync(DbContextOptions<ApplicationDbContext> options, Activity template, UserProfile admin)
    {
        var checks = new PaymentCompletionChecks(options, template, admin);
        await checks.CompletesAfterIncompleteReply();
        await checks.ClosesOnlyExpiredUnpaidAttempts();
        Console.WriteLine("PASS: incomplete reply, refused confirmation, and closing an expired unpaid attempt.");
    }

    private async Task CompletesAfterIncompleteReply()
    {
        var offer = await AddOfferAsync();
        using var gateway = new Gateway { AmountOffset = 1 };
        await UseCheckout(gateway, checkout => checkout.StartAsync(offer.RequestId, Owner, offer.OfferId, default));
        var incomplete = await ReadPaymentAsync(offer);
        Require(incomplete is { Status: "Unknown", ProviderMessageId: "message", ProviderInstructionId: null },
            "An incomplete reply keeps the message ID");

        await UseCheckout(gateway, checkout => checkout.CheckAsync(offer.RequestId, Owner, offer.OfferId, default));
        Require((await ReadPaymentAsync(offer)).ProviderInstructionId is null, "A different amount is never matched");

        gateway.AmountOffset = 0;
        var status = await UseCheckout(gateway, checkout => checkout.CheckAsync(offer.RequestId, Owner, offer.OfferId, default));
        Require(status.State == "simulationAvailable" &&
            await ReadPaymentAsync(offer) is { Status: "Pending", ProviderInstructionId: "instruction" },
            "Checking the message recovers the missing instruction ID");

        gateway.AcceptsConfirmation = false;
        await UseCheckout(gateway, checkout => checkout.SimulateAsync(offer.RequestId, Owner, offer.OfferId, default));
        Require(await ReadPaymentAsync(offer) is { Status: "Pending", ConfirmedAt: null }, "A refused confirmation records nothing");

        gateway.AcceptsConfirmation = true;
        await UseCheckout(gateway, checkout => checkout.SimulateAsync(offer.RequestId, Owner, offer.OfferId, default));
        var paid = await ReadPaymentAsync(offer);
        Require(paid is { Status: "Succeeded", ExecutionMode: "Demo" } && paid.TransactionId == incomplete.TransactionId &&
            gateway.Initiations == 1, "The same payment completes after one initiation");
        Require(await CloseAsync(gateway, offer, confirmed: true) is not null, "A completed payment cannot be closed");
    }

    private async Task ClosesOnlyExpiredUnpaidAttempts()
    {
        var offer = await AddOfferAsync();
        using var gateway = new Gateway();
        await UseCheckout(gateway, checkout => checkout.StartAsync(offer.RequestId, Owner, offer.OfferId, default));

        await using var database = new ApplicationDbContext(options);
        var payment = await ReadPaymentAsync(offer);
        Task SetStarted(DateTime time) => database.PaymentTransactions.Where(row => row.TransactionId == payment.TransactionId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.StartedAt, time));

        await SetStarted(DateTime.UtcNow.AddMinutes(-1));
        Require(await CloseAsync(gateway, offer, confirmed: true) is not null, "A payable offer keeps its attempt");

        await database.ActivityOffers.Where(item => item.OfferId == offer.OfferId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.PublishAt, DateTime.UtcNow.AddMinutes(-1)));
        Require(await CloseAsync(gateway, offer, confirmed: false) is not null, "The admin must confirm nothing was received");
        await SetStarted(DateTime.UtcNow);
        Require(await CloseAsync(gateway, offer, confirmed: true) is not null, "A request still in progress cannot be closed");
        Require((await ReadPaymentAsync(offer)).Status == "Unknown", "Refused attempts to close change nothing");

        await SetStarted(DateTime.UtcNow.AddMinutes(-1));
        Require(await CloseAsync(gateway, offer, confirmed: true) is null, "An expired unpaid attempt can be closed");
        Require((await ReadPaymentAsync(offer)).Status == "Expired", "The closed attempt stays in the payment history");
        Require(await CloseAsync(gateway, offer, confirmed: true) is not null, "An attempt closes once");
    }

    private int Owner => template.OrganizerId!.Value;

    private async Task<ActivityOffer> AddOfferAsync()
    {
        await using var database = new ApplicationDbContext(options);
        return await PublicationRecoveryChecks.AddAcceptedOfferAsync(database, template, admin);
    }

    private Task<string?> CloseAsync(Gateway gateway, ActivityOffer offer, bool confirmed) =>
        UseCheckout(gateway, checkout => checkout.CloseExpiredAsync(offer.RequestId, offer.OfferId, confirmed, default));

    // Each request uses its own DbContext, as separate browser requests do.
    private async Task<T> UseCheckout<T>(Gateway gateway, Func<PublicationCheckoutService, Task<T>> action)
    {
        await using var database = new ApplicationDbContext(options);
        var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        app.Configuration["CliqSandbox:EnablePaymentSimulation"] = "true";
        return await action(new PublicationCheckoutService(database,
            new CliqSandboxClient(new HttpClient(gateway, disposeHandler: false)), app.Environment, app.Configuration,
            NullLogger<PublicationCheckoutService>.Instance));
    }

    private async Task<PaymentTransaction> ReadPaymentAsync(ActivityOffer offer)
    {
        await using var database = new ApplicationDbContext(options);
        return await (from payment in database.PaymentTransactions.AsNoTracking()
            join invoice in database.Invoices on payment.InvoiceId equals invoice.InvoiceId
            where invoice.OfferId == offer.OfferId
            select payment).SingleAsync();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Leaves the instruction ID out of the first reply, then includes it in the status response.
    private sealed class Gateway : HttpMessageHandler
    {
        private JsonElement sent;
        public int Initiations { get; private set; }
        public int AmountOffset { get; set; }
        public bool AcceptsConfirmation { get; set; } = true;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            object reply;
            if (request.RequestUri!.AbsolutePath.EndsWith("/instruction/confirmation"))
                reply = new { totalResult = AcceptsConfirmation ? "Accepted" : "Rejected", confirmationId = "confirmation" };
            else if (request.Method == HttpMethod.Post)
            {
                Initiations++;
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                sent = body.RootElement.GetProperty("instructionsInfo")[0].Clone();
                reply = new { messageId = "message", totalResult = "Accepted" };
            }
            else
                reply = new
                {
                    messageId = "message", totalResult = "Accepted",
                    instructionsInfo = new[]
                    {
                        new
                        {
                            instructionId = "instruction", result = "Accepted",
                            identifications = sent.GetProperty("identifications"), accounts = sent.GetProperty("accounts"),
                            trxAmount = new
                            {
                                amount = sent.GetProperty("trxAmount").GetProperty("amount").GetDecimal() + AmountOffset,
                                currency = "JOD"
                            }
                        }
                    }
                };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(reply)) };
        }
    }
}
