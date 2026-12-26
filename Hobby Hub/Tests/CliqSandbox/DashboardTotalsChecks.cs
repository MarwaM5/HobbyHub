using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

// Compares the dashboard before and after a booking, because the database can already contain payments.
internal static class DashboardTotalsChecks
{
    public static async Task RunAsync(DbContextOptions<ApplicationDbContext> options, Activity template, UserProfile member)
    {
        await using var database = new ApplicationDbContext(options);
        var before = await ReadTotalsAsync(options);

        var activityId = await AddPaidBookingAsync(database, template, member);
        var booked = await ReadTotalsAsync(options);
        Require(booked.CommissionFils - before.CommissionFils == 1500, "The dashboard includes the 15% sandbox commission");
        Require(booked.OutstandingFils - before.OutstandingFils == 8500, "The dashboard includes the organizer's sandbox share");
        Require(booked.Ready - before.Ready == 1, "A finished activity is ready to settle");
        Require(booked.GrossFils - before.GrossFils == 10000 && booked.PaidBookings - before.PaidBookings == 1,
            "The dashboard includes what the member paid");

        database.OrganizerPayouts.Add(new OrganizerPayout
        {
            ActivityId = activityId, RecipientName = "Test organizer", TransferMethod = "CliQ", ReceivingProvider = "Test bank",
            RecipientAccountNumber = "test-account", Status = "Paid", AmountFils = 8500, CreatedByUserId = member.UserId,
            PaidAt = DateTime.UtcNow
        });
        await database.SaveChangesAsync();
        var settled = await ReadTotalsAsync(options);
        Require(settled.OutstandingFils == before.OutstandingFils && settled.Ready == before.Ready,
            "A settled activity leaves the outstanding total");
        Require(settled.CommissionFils == booked.CommissionFils, "Settling keeps the HobbyHub commission");
        Require(settled.PaidToOrganizersFils - booked.PaidToOrganizersFils == 8500, "The transfer moves to the sent amount");
        Console.WriteLine("PASS: dashboard commission, organizer share, ready count, and settled activity.");
    }

    private static async Task<int> AddPaidBookingAsync(ApplicationDbContext database, Activity template, UserProfile member)
    {
        var now = DateTime.UtcNow;
        var activity = new Activity
        {
            OrganizerId = template.OrganizerId, HobbyId = template.HobbyId, CategoryId = template.CategoryId,
            Title = "Dashboard totals integration test", Description = "Isolated finished activity fixture.",
            Level = "Beginner", ActivityType = "Class", Capacity = 1, TicketPriceFils = 10000, CommissionPercent = 15,
            Delivery = "InPerson", VenueAddress = "Test venue", Status = "Published",
            PublishAt = now.AddDays(-5), BookingClosesAt = now.AddDays(-3)
        };
        database.Activities.Add(activity);
        await database.SaveChangesAsync();

        database.ActivitySessions.Add(new ActivitySession
        {
            ActivityId = activity.ActivityId, StartsAt = now.AddDays(-2), EndsAt = now.AddDays(-2).AddHours(1)
        });
        var enrollment = new Enrollment
        {
            UserId = member.UserId, ActivityId = activity.ActivityId, Status = "Confirmed",
            BookedPriceFils = 10000, BookedCommissionPercent = 15, ConfirmedAt = now.AddDays(-4)
        };
        database.Enrollments.Add(enrollment);
        await database.SaveChangesAsync();

        database.PaymentTransactions.Add(new PaymentTransaction
        {
            Purpose = "EnrollmentPayment", EnrollmentId = enrollment.EnrollmentId, Method = "CliQ", PaymentProvider = "JoPACC",
            ExecutionMode = "Demo", Status = "Succeeded", AmountFils = 10000, PaymentRequestKey = Guid.NewGuid().ToString(),
            StartedAt = now.AddDays(-4), ConfirmedAt = now.AddDays(-4)
        });
        await database.SaveChangesAsync();
        return activity.ActivityId;
    }

    private static async Task<DashboardSettlementTotals> ReadTotalsAsync(DbContextOptions<ApplicationDbContext> options)
    {
        await using var database = new ApplicationDbContext(options);
        var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });

        // Without a browser request, the preview clock returns the real time.
        var clock = new ActivityPreviewClock(app.Environment, new HttpContextAccessor(), new EphemeralDataProtectionProvider());
        var settlements = new OrganizerSettlementService(database, clock, new CliqSandboxClient(new HttpClient()), PayPalChecks.CreateClient(new HttpClient()),
            app.Environment, app.Configuration);
        return await settlements.ReadDashboardTotalsAsync(default);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
