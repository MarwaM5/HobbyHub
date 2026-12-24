using System.Net;
using System.Text.Json;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

// JoPACC accepts the payment at the start time. The two-minute seat hold has ended by the late time.
internal sealed class LateConfirmationChecks(DbContextOptions<ApplicationDbContext> options, Activity template,
    UserProfile member, UserProfile otherMember, DateTimeOffset start)
{
    private readonly DateTimeOffset late = start.AddMinutes(3);

    public static async Task RunAsync(DbContextOptions<ApplicationDbContext> options, Activity template,
        UserProfile member, UserProfile otherMember, DateTimeOffset start)
    {
        var checks = new LateConfirmationChecks(options, template, member, otherMember, start);
        await checks.ConfirmsWhenOneSeatIsFree();
        await checks.RefusesWhenActivityIsFull();
        await checks.RefusesWhenBookingIsClosed();
        await checks.ConfirmsOnceWhenClickedTwice();
        await checks.NeverOverbooksTheLastSeat();
        Console.WriteLine("PASS: late confirmation with a free seat, full activity, closed booking, and concurrent requests.");
    }

    private async Task ConfirmsWhenOneSeatIsFree()
    {
        using var gateway = new AcceptingGateway();
        var activityId = await StartPaymentAsync(gateway, start.AddDays(1));
        var before = await ReadBookingAsync(activityId);

        var result = await ConfirmAsync(gateway, activityId, late);

        var after = await ReadBookingAsync(activityId);
        Require(result.State == "simulatedConfirmed", "A late confirmation succeeds while a seat is free");
        Require(after.Enrollment.EnrollmentId == before.Enrollment.EnrollmentId &&
            after.Payment.TransactionId == before.Payment.TransactionId &&
            after.Payment.PaymentRequestKey == before.Payment.PaymentRequestKey,
            "A late confirmation reuses the enrollment and payment");
        RequireConfirmed(after);
        Require(gateway.Initiations == 1, "A late confirmation never initiates another payment");
    }

    private async Task RefusesWhenActivityIsFull()
    {
        using var gateway = new AcceptingGateway();
        var activityId = await StartPaymentAsync(gateway, start.AddDays(1));
        Require((await ReserveForOtherMemberAsync(activityId)).State == PaidEnrollmentState.Reserved,
            "Another member can take the released seat");

        var result = await ConfirmAsync(gateway, activityId, late);

        Require(result.State == "unavailable" && result.Message.Contains("full"), "A full activity refuses a late confirmation");
        RequireStillPending(await ReadBookingAsync(activityId));
        Require(gateway is { Initiations: 1, Confirmations: 0 }, "A refused booking never reaches JoPACC confirmation");
    }

    private async Task RefusesWhenBookingIsClosed()
    {
        using var gateway = new AcceptingGateway();
        var activityId = await StartPaymentAsync(gateway, late.AddSeconds(-30));

        var result = await ConfirmAsync(gateway, activityId, late);

        Require(result.State == "unavailable" && result.Message.Contains("closed"), "Closed booking refuses a late confirmation");
        RequireStillPending(await ReadBookingAsync(activityId));
        Require(gateway is { Initiations: 1, Confirmations: 0 }, "A refused booking never reaches JoPACC confirmation");
    }

    private async Task ConfirmsOnceWhenClickedTwice()
    {
        using var gateway = new AcceptingGateway();
        var activityId = await StartPaymentAsync(gateway, start.AddDays(1));

        var results = await Task.WhenAll(ConfirmAsync(gateway, activityId, late), ConfirmAsync(gateway, activityId, late));

        Require(results.All(result => result.State == "simulatedConfirmed"), "Both clicks report the same confirmed booking");
        RequireConfirmed(await ReadBookingAsync(activityId));
        Require(gateway.Initiations == 1, "Concurrent confirmations never initiate another payment");
    }

    private async Task NeverOverbooksTheLastSeat()
    {
        // Repeat because either request can reach the activity lock first.
        for (var round = 0; round < 6; round++)
        {
            using var gateway = new AcceptingGateway();
            var activityId = await StartPaymentAsync(gateway, start.AddDays(1));

            var confirmation = ConfirmAsync(gateway, activityId, late);
            var reservation = ReserveForOtherMemberAsync(activityId);
            await Task.WhenAll(confirmation, reservation);

            var memberConfirmed = (await confirmation).State == "simulatedConfirmed";
            var otherReserved = (await reservation).State == PaidEnrollmentState.Reserved;
            Require(memberConfirmed != otherReserved, "Exactly one member gets the last seat");
        }
    }

    private async Task<int> StartPaymentAsync(AcceptingGateway gateway, DateTimeOffset bookingClosesAt)
    {
        var activity = new Activity
        {
            OrganizerId = template.OrganizerId, HobbyId = template.HobbyId, CategoryId = template.CategoryId,
            Title = "Late confirmation integration test", Description = "Isolated expired hold fixture.",
            Level = "Beginner", ActivityType = "Class", Capacity = 1, TicketPriceFils = 5000,
            Delivery = "InPerson", VenueAddress = "Test venue", Status = "Published",
            PublishAt = start.UtcDateTime.AddDays(-1), BookingClosesAt = bookingClosesAt.UtcDateTime
        };
        await using var database = new ApplicationDbContext(options);
        database.Activities.Add(activity);
        await database.SaveChangesAsync();

        var started = await CreateCheckout(database, gateway, start)
            .StartAsync(activity.ActivityId, member.IdentityUserId, TimeSpan.FromMinutes(2), default);
        Require(started.State == "pending", "JoPACC accepts the payment before the hold ends");
        return activity.ActivityId;
    }

    // Each request uses its own DbContext, as separate browser requests do.
    private async Task<CliqCheckoutStatus> ConfirmAsync(AcceptingGateway gateway, int activityId, DateTimeOffset time)
    {
        await using var database = new ApplicationDbContext(options);
        return await CreateCheckout(database, gateway, time)
            .SimulateApprovalAsync(activityId, member.IdentityUserId, default);
    }

    private async Task<PaidEnrollmentResult> ReserveForOtherMemberAsync(int activityId)
    {
        await using var database = new ApplicationDbContext(options);
        return await new PaidEnrollmentService(database, new FixedClock(late))
            .ReserveAsync(activityId, otherMember.IdentityUserId, TimeSpan.FromMinutes(2), default);
    }

    // SingleAsync also proves the member has one enrollment and one payment for this activity.
    private async Task<(Enrollment Enrollment, PaymentTransaction Payment)> ReadBookingAsync(int activityId)
    {
        await using var database = new ApplicationDbContext(options);
        var enrollment = await database.Enrollments.AsNoTracking()
            .SingleAsync(row => row.ActivityId == activityId && row.UserId == member.UserId);
        var payment = await database.PaymentTransactions.AsNoTracking()
            .SingleAsync(row => row.EnrollmentId == enrollment.EnrollmentId);
        return (enrollment, payment);
    }

    private static CliqCheckoutService CreateCheckout(ApplicationDbContext database, AcceptingGateway gateway, DateTimeOffset time)
    {
        var clock = new FixedClock(time);
        return new CliqCheckoutService(database, new PaidEnrollmentService(database, clock),
            new CliqSandboxClient(new HttpClient(gateway, disposeHandler: false)),
            NullLogger<CliqCheckoutService>.Instance, clock);
    }

    private static void RequireConfirmed((Enrollment Enrollment, PaymentTransaction Payment) booking) =>
        Require(booking.Enrollment is { Status: "Confirmed", HoldExpiresAt: null, ConfirmedAt: not null } &&
            booking.Payment is { Status: "Succeeded", ExecutionMode: "Demo", ConfirmedAt: not null },
            "The stored enrollment and payment are confirmed together");

    private static void RequireStillPending((Enrollment Enrollment, PaymentTransaction Payment) booking) =>
        Require(booking.Enrollment is { Status: "PendingPayment", ConfirmedAt: null } &&
            booking.Payment is { Status: "Pending", ExecutionMode: "Sandbox", ConfirmedAt: null },
            "A refused confirmation leaves the stored rows unchanged");

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FixedClock(DateTimeOffset time) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => time;
    }

    // Accepts one payment, then reports that same payment as Accepted, without contacting JoPACC.
    private sealed class AcceptingGateway : HttpMessageHandler
    {
        private string statusResponse = "";
        public int Initiations { get; private set; }
        public int Confirmations { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/instruction/confirmation"))
            {
                Confirmations++;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""{"totalResult":"Accepted","confirmationId":"late-confirmation"}""")
                };
            }
            if (request.Method == HttpMethod.Post)
            {
                Initiations++;
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                var instruction = body.RootElement.GetProperty("instructionsInfo")[0];
                statusResponse = JsonSerializer.Serialize(new
                {
                    messageId = "late-message",
                    totalResult = "Accepted",
                    instructionsInfo = new[]
                    {
                        new
                        {
                            instructionId = "late-instruction",
                            result = "Accepted",
                            identifications = instruction.GetProperty("identifications"),
                            trxAmount = instruction.GetProperty("trxAmount")
                        }
                    }
                });
            }
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(statusResponse) };
        }
    }
}
