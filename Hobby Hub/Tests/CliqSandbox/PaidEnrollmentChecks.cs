using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

internal static class PaidEnrollmentChecks
{
    public static async Task RunAsync(string connectionString)
    {
        var settings = new SqlConnectionStringBuilder(connectionString);
        var isolated = settings.InitialCatalog == "HobbyHub_CloneImages_06f316b5" ||
            settings.InitialCatalog.StartsWith("HobbyHub_HoldTest_", StringComparison.Ordinal);
        if (!isolated || settings.DataSource != "localhost")
            throw new InvalidOperationException("Use the isolated HobbyHub acceptance database.");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString).Options;
        await using var setup = new ApplicationDbContext(options);
        var members = await setup.UserProfiles.Where(profile =>
            profile.IdentityUser.Email == "discovery-bank-check@example.test" ||
            profile.IdentityUser.Email == "free-seat-race@example.test").OrderBy(profile => profile.UserId).ToListAsync();
        Require(members.Count == 2, "Two synthetic member accounts are required");

        var hobby = await setup.Hobbies.SingleAsync(item => item.Slug == "pottery");
        var organizer = await setup.Organizers.Where(item => item.Email.EndsWith("@example.test"))
            .OrderBy(item => item.OrganizerId).FirstAsync();
        var now = new DateTimeOffset(2030, 6, 1, 9, 0, 0, TimeSpan.Zero);
        var activity = new Activity
        {
            OrganizerId = organizer.OrganizerId, HobbyId = hobby.HobbyId, CategoryId = hobby.CategoryId,
            Title = "Paid last seat integration test", Description = "Isolated payment reservation fixture.",
            Level = "Beginner", ActivityType = "Class", Capacity = 1, TicketPriceFils = 5125,
            CommissionPercent = 15, Delivery = "InPerson", VenueAddress = "Test venue", Status = "Published",
            PublishAt = now.UtcDateTime.AddDays(-1), BookingClosesAt = now.UtcDateTime.AddDays(1)
        };
        setup.Activities.Add(activity);
        await setup.SaveChangesAsync();

        async Task<PaidEnrollmentResult> Reserve(int index, DateTimeOffset time)
        {
            await using var worker = new ApplicationDbContext(options);
            var service = new PaidEnrollmentService(worker, new FrozenClock(time));
            return await service.ReserveAsync(activity.ActivityId, members[index].IdentityUserId,
                TimeSpan.FromMinutes(2), CancellationToken.None);
        }

        var results = await Task.WhenAll(Reserve(0, now), Reserve(1, now));
        var winner = Array.FindIndex(results, result => result.State == PaidEnrollmentState.Reserved);
        Require(winner >= 0 && results[1 - winner].State == PaidEnrollmentState.SoldOut, "Exactly one member gets the last held seat");
        var reservation = results[winner];
        var retry = await Reserve(winner, now.AddSeconds(10));
        Require(retry.State == PaidEnrollmentState.AlreadyPending && retry.PaymentId == reservation.PaymentId &&
            retry.HoldExpiresAt == reservation.HoldExpiresAt, "Retry retains the same payment and original deadline");

        var original = await setup.PaymentTransactions.AsNoTracking().SingleAsync(row => row.TransactionId == reservation.PaymentId);
        var enrollment = await setup.Enrollments.AsNoTracking().SingleAsync(row => row.EnrollmentId == original.EnrollmentId);
        Require(original.AmountFils == 5125 && Guid.TryParse(original.PaymentRequestKey, out _) &&
            original.Status == "Created" && original.Method == "CliQ" && original.ExecutionMode == "Sandbox",
            "The payment attempt stores the database price, stable key and Sandbox mode");
        Require(enrollment.Status == "PendingPayment" && enrollment.ConfirmedAt is null &&
            enrollment.BookedCommissionPercent == 15, "Reserving never confirms the booking");

        // Nothing was sent to JoPACC yet, so the same attempt can resume with a new hold.
        var resumed = await Reserve(winner, now.AddMinutes(3));
        Require(resumed.State == PaidEnrollmentState.AlreadyPending && resumed.PaymentId == reservation.PaymentId &&
            resumed.HoldExpiresAt == now.UtcDateTime.AddMinutes(5), "An unsent attempt resumes with the same payment");

        // Provider references mean JoPACC received the request, so its outcome must be resolved first.
        await setup.PaymentTransactions.Where(row => row.TransactionId == reservation.PaymentId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, "Pending")
                .SetProperty(row => row.ProviderMessageId, "fixture-message")
                .SetProperty(row => row.ProviderInstructionId, "fixture-instruction"));
        var afterExpiry = await Reserve(winner, now.AddMinutes(6));
        Require(afterExpiry.State == PaidEnrollmentState.NeedsReconciliation && afterExpiry.PaymentId == reservation.PaymentId &&
            await setup.PaymentTransactions.CountAsync(row => row.EnrollmentId == original.EnrollmentId) == 1,
            "An expired hold cannot create a second attempt while the earlier payment outcome is unresolved");
        Require((await Reserve(1 - winner, now.AddMinutes(6))).State == PaidEnrollmentState.Reserved,
            "Another member can reserve a seat after the old hold expires");
        await VerifySandboxInitiation(setup, options, activity, members[0], members[1], now);
        await LateConfirmationChecks.RunAsync(options, activity, members[0], members[1], now);
        await DashboardTotalsChecks.RunAsync(options, activity, members[0]);
        await PublicationRecoveryChecks.RunAsync(options, activity, members[0]);
        await PaymentCompletionChecks.RunAsync(options, activity, members[0]);
        Console.WriteLine("PASS: atomic paid last seat, same attempt on retry, stored amount, pending state, and expired hold safeguards.");
    }

    private static async Task VerifySandboxInitiation(ApplicationDbContext setup,
        DbContextOptions<ApplicationDbContext> options, Activity existing, UserProfile member, UserProfile demoMember, DateTimeOffset now)
    {
        var activity = new Activity
        {
            OrganizerId = existing.OrganizerId, HobbyId = existing.HobbyId, CategoryId = existing.CategoryId,
            Title = "CliQ initiation integration test", Description = "Isolated sandbox initiation fixture.",
            Level = "Beginner", ActivityType = "Class", Capacity = 2, TicketPriceFils = 4800,
            Delivery = "InPerson", VenueAddress = "Test venue", Status = "Published",
            PublishAt = now.UtcDateTime.AddDays(-1), BookingClosesAt = now.UtcDateTime.AddDays(1)
        };
        setup.Activities.Add(activity);
        await setup.SaveChangesAsync();

        await using var database = new ApplicationDbContext(options);
        using var handler = new InitiationHandler();
        using var http = new HttpClient(handler);
        var checkout = new CliqCheckoutService(database, new PaidEnrollmentService(database, new FrozenClock(now)),
            new CliqSandboxClient(http), NullLogger<CliqCheckoutService>.Instance, new FrozenClock(now));
        var duration = TimeSpan.FromMinutes(2);
        var first = await checkout.StartAsync(activity.ActivityId, member.IdentityUserId, duration, default);
        var retry = await checkout.StartAsync(activity.ActivityId, member.IdentityUserId, duration, default);
        var check = await checkout.CheckAsync(activity.ActivityId, member.IdentityUserId, default);
        var payment = await checkout.FindAttemptAsync(activity.ActivityId, member.IdentityUserId, default);
        Require(first.State == "pending" && retry.State == "pending" && check.State == "pending",
            "Initiation and a status response must not confirm enrollment");
        Require(handler.Starts == 1 && handler.StatusChecks == 1, "A second click must not initiate another payment");
        Require(payment is { Status: "Pending", ProviderMessageId: "fixture-message", ProviderInstructionId: "fixture-instruction" },
            "Provider references must be retained");
        var enrollment = await database.Enrollments.AsNoTracking().SingleAsync(row => row.EnrollmentId == payment!.EnrollmentId);
        Require(enrollment.Status == "PendingPayment" && enrollment.ConfirmedAt is null,
            "An initiation response never sets a confirmation timestamp");
        Console.WriteLine("PASS: one gateway initiation, saved provider references, status lookup, and no premature enrollment.");

        var blocked = await checkout.CheckAsync(activity.ActivityId, member.IdentityUserId, default, useLocalDemo: true);
        Require(blocked.State == "review" && handler.StatusChecks == 1,
            "Demo mode must not contact JoPACC or confirm an existing academy attempt");

        var demo = await checkout.StartAsync(activity.ActivityId, demoMember.IdentityUserId, duration, default, useLocalDemo: true);
        var demoAttempt = await checkout.FindAttemptAsync(activity.ActivityId, demoMember.IdentityUserId, default);
        var early = await checkout.CheckAsync(activity.ActivityId, demoMember.IdentityUserId, default, useLocalDemo: true);
        Require(demo.State == "pending" && early.State == "pending" &&
            demoAttempt is { ExecutionMode: "Demo", TransferReference: not null, ProviderMessageId: null } &&
            demoAttempt.TransferReference.StartsWith("LOCAL-", StringComparison.Ordinal),
            "Simulation must hold the seat and store a local reference separate from JoPACC");

        await using var later = new ApplicationDbContext(options);
        var laterClock = new FrozenClock(now.AddSeconds(5));
        var laterCheckout = new CliqCheckoutService(later, new PaidEnrollmentService(later, laterClock),
            new CliqSandboxClient(http), NullLogger<CliqCheckoutService>.Instance, laterClock);
        var completed = await laterCheckout.CheckAsync(activity.ActivityId, demoMember.IdentityUserId, default, useLocalDemo: true);
        var repeated = await laterCheckout.CheckAsync(activity.ActivityId, demoMember.IdentityUserId, default, useLocalDemo: true);
        var completedAttempt = await laterCheckout.FindAttemptAsync(activity.ActivityId, demoMember.IdentityUserId, default);
        var confirmedEnrollment = await later.Enrollments.AsNoTracking()
            .SingleAsync(row => row.EnrollmentId == demoAttempt!.EnrollmentId);
        Require(completed.State == "confirmed" && repeated.State == "confirmed" &&
            completedAttempt is { Status: "Succeeded", ExecutionMode: "Demo" } &&
            confirmedEnrollment.Status == "Confirmed" && confirmedEnrollment.HoldExpiresAt is null &&
            handler.Starts == 1 && handler.StatusChecks == 1,
            "Simulation must confirm the same enrollment once, without going through JoPACC");
        Console.WriteLine("PASS: isolated local demo initiation, stored distinction, delayed confirmation and repeat checks.");
    }

    private sealed class InitiationHandler : HttpMessageHandler
    {
        public int Starts { get; private set; }
        public int StatusChecks { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Method == HttpMethod.Post) Starts++;
            else StatusChecks++;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("""{"messageId":"fixture-message","totalResult":"Success","instructionsInfo":[{"instructionId":"fixture-instruction"}]}""")
            });
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class FrozenClock(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
