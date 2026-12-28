using System.Globalization;

namespace Hobby_Hub.Services.Activities;

// The database keeps UTC. Members read the time of Amman.
public static class AmmanTime
{
    public static DateTime From(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), ActivitySubmissionRules.Amman);

    // Example: 5:00 pm
    public static string Time(DateTime utc) => From(utc).ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();

    // Example: Sat 2 Jan, 5:00 pm. activity-media.js writes the same form.
    public static string DayAndTime(DateTime utc) =>
        From(utc).ToString("ddd d MMM", CultureInfo.InvariantCulture) + ", " + Time(utc);
}
