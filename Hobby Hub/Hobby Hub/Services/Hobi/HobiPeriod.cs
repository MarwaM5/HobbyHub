using System.Globalization;
using Hobby_Hub.Services.Activities;
using static Hobby_Hub.Services.Hobi.HobiText;

namespace Hobby_Hub.Services.Hobi;

// A stretch of days in Amman time, saved in UTC. The week starts on Sunday, as on the dashboards.
public record HobiPeriod(string Key, DateTime From, DateTime To)
{
    private static readonly Dictionary<string, (string English, string Arabic)> Words = new()
    {
        ["today"] = ("today", "اليوم"), ["tomorrow"] = ("tomorrow", "غدًا"), ["this_week"] = ("this week", "هذا الأسبوع"), ["weekend"] = ("this weekend", "عطلة نهاية الأسبوع"), ["next_week"] = ("next week", "الأسبوع القادم"), ["last_week"] = ("last week", "الأسبوع الماضي"),
        ["this_month"] = ("this month", "هذا الشهر"), ["last_month"] = ("last month", "الشهر الماضي"), ["next_month"] = ("next month", "الشهر القادم"), ["this_year"] = ("this year", "هذه السنة")
    };

    public static IEnumerable<string> Keys => Words.Keys;

    public static HobiPeriod? Find(string? key, DateTime utcNow)
    {
        var today = AmmanTime.From(utcNow).Date;
        var week = today.AddDays(-(int)today.DayOfWeek);
        var month = new DateTime(today.Year, today.Month, 1);
        (DateTime From, DateTime To)? days = key switch
        {
            "today" => (today, today.AddDays(1)),
            "tomorrow" => (today.AddDays(1), today.AddDays(2)),
            "this_week" => (week, week.AddDays(7)),
            // Friday and Saturday
            "weekend" => (week.AddDays(5), week.AddDays(7)),
            "next_week" => (week.AddDays(7), week.AddDays(14)),
            "last_week" => (week.AddDays(-7), week),
            "this_month" => (month, month.AddMonths(1)),
            "last_month" => (month.AddMonths(-1), month),
            "next_month" => (month.AddMonths(1), month.AddMonths(2)),
            "this_year" => (new DateTime(today.Year, 1, 1), new DateTime(today.Year + 1, 1, 1)),
            _ => null
        };
        return days is { } found ? new HobiPeriod(key!, ActivitySubmissionRules.ToUtc(found.From), ActivitySubmissionRules.ToUtc(found.To)) : null;
    }

    // Example: this week, 27 Dec to 2 Jan
    public string Name(bool arabic)
    {
        var first = AmmanTime.From(From);
        var last = AmmanTime.From(To).AddDays(-1);
        var word = Say(arabic, Words[Key].English, Words[Key].Arabic);
        return first.Date == last.Date ? word : arabic
            ? $"{word}، من {first.Day}/{first.Month} إلى {last.Day}/{last.Month}"
            : $"{word}, {first.ToString("d MMM", CultureInfo.InvariantCulture)} to {last.ToString("d MMM", CultureInfo.InvariantCulture)}";
    }
}
