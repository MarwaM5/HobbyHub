using System.Net;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

// JoPACC times out on the first publication payment, then the organizer resumes the same attempt.
internal static class PublicationRecoveryChecks
{
    public static async Task RunAsync(DbContextOptions<ApplicationDbContext> options, Activity template, UserProfile admin)
    {
        await using var database = new ApplicationDbContext(options);
        var offer = await AddAcceptedOfferAsync(database, template, admin);
        var organizerId = template.OrganizerId!.Value;
        using var handler = new RecoveringHandler { TimesOut = true };
        using var http = new HttpClient(handler);

        async Task<string> Start()
        {
            await using var worker = new ApplicationDbContext(options);
            var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
            app.Configuration["CliqSandbox:EnablePaymentSimulation"] = "true";
            var checkout = new PublicationCheckoutService(worker, new CliqSandboxClient(http), app.Environment,
                app.Configuration, NullLogger<PublicationCheckoutService>.Instance);
            return await checkout.StartAsync(offer.RequestId, organizerId, offer.OfferId, default);
        }

        Task<PaymentTransaction> ReadPayment() =>
            (from payment in database.PaymentTransactions.AsNoTracking()
             join invoice in database.Invoices on payment.InvoiceId equals invoice.InvoiceId
             where invoice.OfferId == offer.OfferId
             select payment).SingleAsync();

        // Moves the last request back instead of waiting 20 real seconds.
        Task<int> PassWaitingTime(int paymentId) => database.PaymentTransactions
            .Where(payment => payment.TransactionId == paymentId)
            .ExecuteUpdateAsync(update => update.SetProperty(payment => payment.StartedAt, DateTime.UtcNow.AddSeconds(-21)));

        await Start();
        var timedOut = await ReadPayment();
        Require(timedOut is { Status: "Unknown", ProviderMessageId: null } && handler.Keys.Count == 1,
            "A timeout keeps the attempt for recovery");

        await Start();
        Require(handler.Keys.Count == 1, "An immediate retry does not contact JoPACC");

        await PassWaitingTime(timedOut.TransactionId);
        await database.ActivityOffers.Where(item => item.OfferId == offer.OfferId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.PublishAt, DateTime.UtcNow.AddMinutes(-1)));
        await Start();
        Require(handler.Keys.Count == 1, "An expired offer cannot be resumed");
        await database.ActivityOffers.Where(item => item.OfferId == offer.OfferId)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.PublishAt, offer.PublishAt));

        handler.TimesOut = false;
        await Task.WhenAll(Start(), Start());
        var resumed = await ReadPayment();
        Require(handler.Keys.Count == 2 && handler.Keys[0] == handler.Keys[1],
            "Two clicks send one request with the original key");
        Require(resumed.TransactionId == timedOut.TransactionId && resumed.AmountFils == timedOut.AmountFils &&
            resumed is { Status: "Pending", ProviderMessageId: "recovered-message", ProviderInstructionId: "recovered-instruction" },
            "Recovery saves the references on the same payment");

        await PassWaitingTime(resumed.TransactionId);
        await Start();
        Require(handler.Keys.Count == 2, "A payment with JoPACC references is never sent again");
        var request = await database.ActivityRequests.AsNoTracking().SingleAsync(item => item.RequestId == offer.RequestId);
        Require(request.ReviewStatus == "AwaitingFees", "Resuming alone does not mark the fees as paid");
        Console.WriteLine("PASS: publication timeout, same-payment recovery, double click, and expired offer.");
    }

    internal static async Task<ActivityOffer> AddAcceptedOfferAsync(ApplicationDbContext database, Activity template, UserProfile admin)
    {
        var now = DateTime.UtcNow;
        var activity = new Activity
        {
            OrganizerId = template.OrganizerId, HobbyId = template.HobbyId, CategoryId = template.CategoryId,
            Title = "Publication recovery integration test", Description = "Isolated publication payment fixture.",
            Level = "Beginner", ActivityType = "Class", Capacity = 5, TicketPriceFils = 10000, CommissionPercent = 15,
            Delivery = "InPerson", VenueAddress = "Test venue", Status = "Draft",
            PublishAt = now.AddDays(2), BookingClosesAt = now.AddDays(4)
        };
        database.Activities.Add(activity);
        await database.SaveChangesAsync();

        var request = new ActivityRequest
        {
            ActivityId = activity.ActivityId, SubmitterName = "Test organizer", SubmitterEmail = "recovery@example.test",
            SubmitterPhone = "0790000000", SubmittedBusinessName = "Test studio", PreferredContact = "Email",
            ReviewStatus = "AwaitingFees", AcceptedTermsAt = now, SubmittedAt = now
        };
        database.ActivityRequests.Add(request);
        await database.SaveChangesAsync();

        var offer = new ActivityOffer
        {
            RequestId = request.RequestId, VersionNumber = 1, PreparedByUserId = admin.UserId, PreparedAt = now, SentAt = now,
            PublishAt = activity.PublishAt, BookingClosesAt = activity.BookingClosesAt, TicketPriceFils = 10000,
            CommissionPercent = 15, ListingFeeFils = 3000, ReceivingAccountName = "HobbyHub test", ReceivingMethod = "CliQ",
            ReceivingProvider = "Test bank", ReceivingAccountNumber = "JO00TEST" + new string('0', 22),
            ReplyDecision = "Accepted", ReplyChannel = "Portal", ReplyReference = "TEST-RECOVERY", RepliedAt = now
        };
        database.ActivityOffers.Add(offer);
        await database.SaveChangesAsync();
        return offer;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class RecoveringHandler : HttpMessageHandler
    {
        public bool TimesOut { get; set; }
        public List<string> Keys { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            lock (Keys) Keys.Add(request.Headers.GetValues("x-idempotency-key").Single());
            if (TimesOut) throw new TaskCanceledException("Simulated JoPACC timeout");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"messageId":"recovered-message","totalResult":"Accepted","instructionsInfo":[{"instructionId":"recovered-instruction","result":"Accepted"}]}""")
            });
        }
    }
}
