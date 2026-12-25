using System.Globalization;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// The numbers behind the charts. It only reads. organizerId = null means the whole platform.
public class WorkspaceStatisticsService(ApplicationDbContext database, TimeProvider clock)
{
    private const int WeekCount = 8, MonthCount = 6;

    private record Booking(DateTime At, string Hobby, long PaidFils, decimal Percent);
    private record Fee(DateTime At, long ListingFils, long HomepageFils);

    public async Task<WorkspaceStatistics> ReadAsync(int? organizerId, CancellationToken token)
    {
        var today = DateOnly.FromDateTime(ToAmman(clock.GetUtcNow().UtcDateTime));
        // The week starts on Sunday, as in Jordan.
        var thisWeek = today.AddDays(-(int)today.DayOfWeek);
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var weeks = Enumerable.Range(0, WeekCount + 1).Select(i => thisWeek.AddDays(7 * (i - WeekCount + 1))).ToArray();
        var months = Enumerable.Range(0, MonthCount + 1).Select(i => thisMonth.AddMonths(i - MonthCount + 1)).ToArray();

        // Twice the longest period, so the page can compare with the period before.
        var since = ActivitySubmissionRules.ToUtc(thisMonth.AddMonths(1 - 2 * MonthCount).ToDateTime(TimeOnly.MinValue));
        var bookings = await ReadBookingsAsync(organizerId, since, token);
        var fees = organizerId is null ? await ReadFeesAsync(since, token) : [];
        var members = organizerId is null ? await ReadMemberDatesAsync(token) : [];

        var periodStart = weeks[0].ToDateTime(TimeOnly.MinValue);
        var hobbies = bookings.Where(booking => booking.At >= periodStart).GroupBy(booking => booking.Hobby)
            .Select(group => new WorkspaceHobby(group.Key, group.Count()))
            .OrderByDescending(hobby => hobby.Bookings).ThenBy(hobby => hobby.Name).Take(6).ToList();

        return new WorkspaceStatistics(MakePeriod(weeks, "d MMM", bookings, fees, members),
            MakePeriod(months, "MMM", bookings, fees, members), hobbies, members.Count);
    }

    // starts holds the first day of each column, and one more date that closes the last column.
    private static WorkspacePeriod MakePeriod(DateOnly[] starts, string format, List<Booking> bookings, List<Fee> fees,
        List<DateTime> members)
    {
        var columns = starts.Length - 1;
        var labels = starts.Take(columns).Select(day => day.ToString(format, CultureInfo.InvariantCulture)).ToArray();
        var counts = new int[columns];
        var commission = new long[columns];
        var homepage = new long[columns];
        var listing = new long[columns];
        long share = 0;

        for (var i = 0; i < columns; i++)
        {
            var from = starts[i].ToDateTime(TimeOnly.MinValue);
            var to = starts[i + 1].ToDateTime(TimeOnly.MinValue);
            foreach (var booking in bookings.Where(item => item.At >= from && item.At < to))
            {
                var kept = OrganizerSettlementService.Commission(booking.PaidFils, booking.Percent);
                counts[i]++;
                commission[i] += kept;
                share += booking.PaidFils - kept;
            }
            foreach (var fee in fees.Where(item => item.At >= from && item.At < to))
            {
                homepage[i] += fee.HomepageFils;
                listing[i] += fee.ListingFils;
            }
        }

        var first = starts[0].ToDateTime(TimeOnly.MinValue);
        var end = starts[columns].ToDateTime(TimeOnly.MinValue);
        var earlier = first - (end - first);
        return new WorkspacePeriod(labels, counts, commission, homepage, listing, share,
            bookings.Count(booking => booking.At >= earlier && booking.At < first),
            members.Count(joined => joined >= first && joined < end));
    }

    private async Task<List<Booking>> ReadBookingsAsync(int? organizerId, DateTime since, CancellationToken token)
    {
        var rows = await (from enrollment in database.Enrollments.AsNoTracking()
            join activity in database.Activities on enrollment.ActivityId equals activity.ActivityId
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            where enrollment.Status == "Confirmed" && (organizerId == null || activity.OrganizerId == organizerId)
            let at = enrollment.ConfirmedAt ?? enrollment.CreatedAt
            where at >= since
            select new { At = at, hobby.Name, enrollment.BookedPriceFils, enrollment.BookedCommissionPercent }).ToListAsync(token);
        return rows.Select(row => new Booking(ToAmman(row.At), row.Name, row.BookedPriceFils, row.BookedCommissionPercent)).ToList();
    }

    private async Task<List<Fee>> ReadFeesAsync(DateTime since, CancellationToken token)
    {
        var rows = await (from invoice in database.Invoices.AsNoTracking()
            join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
            where invoice.Status == "Paid" && payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded" &&
                (payment.ExecutionMode == "External" || payment.ExecutionMode == "Demo") && payment.ConfirmedAt >= since
            select new { At = payment.ConfirmedAt!.Value, invoice.ListingChargeFils, invoice.HomepageChargeFils }).ToListAsync(token);
        return rows.Select(row => new Fee(ToAmman(row.At), row.ListingChargeFils, row.HomepageChargeFils)).ToList();
    }

    private async Task<List<DateTime>> ReadMemberDatesAsync(CancellationToken token)
    {
        var dates = await (from profile in database.UserProfiles
            join membership in database.UserRoles on profile.IdentityUserId equals membership.UserId
            join role in database.Roles on membership.RoleId equals role.Id
            where role.Name == AccountRoles.User
            select profile.CreatedAt).ToListAsync(token);
        return dates.Select(ToAmman).ToList();
    }

    private static DateTime ToAmman(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), ActivitySubmissionRules.Amman);
}
