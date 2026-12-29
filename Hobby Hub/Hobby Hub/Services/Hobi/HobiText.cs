using Hobby_Hub.Services.Activities;

namespace Hobby_Hub.Services.Hobi;

// Small texts that Hobi writes in the same way everywhere.
public static class HobiText
{
    public static string Say(bool arabic, string english, string arabicText) => arabic ? arabicText : english;

    // Two hidden marks around a text keep an English name and an Arabic sentence from mixing their order.
    public static string Keep(string text) => $"\u2068{text}\u2069";

    public static string Line(params string?[] parts) =>
        string.Join(" · ", parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => Keep(part!)));

    public static string Price(decimal jod, bool arabic) =>
        jod == 0 ? Say(arabic, "Free", "مجاني") : Say(arabic, $"{jod:0.###} JOD", $"{jod:0.###} دينار");

    // Amounts in reports always show the three digits of the fils, as the payment pages do.
    public static string Money(long fils, bool arabic) =>
        Keep(Say(arabic, $"{fils / 1000m:N3} JOD", $"{fils / 1000m:N3} دينار"));

    public static string DayAndTime(DateTime utc, bool arabic)
    {
        var time = AmmanTime.From(utc);
        return arabic
            ? $"{ArabicDays[(int)time.DayOfWeek]} {time.Day}/{time.Month}، {time:h:mm} {(time.Hour < 12 ? "صباحًا" : "مساءً")}"
            : AmmanTime.DayAndTime(utc);
    }

    // Example: Sat 2 Jan, 10:00 am (in 4 days)
    // now = the time that the website uses. On a demo it may be another day than the clock of the computer.
    public static string DateWithDistance(DateTime utc, DateTime now, bool arabic)
    {
        var days = (AmmanTime.From(utc).Date - AmmanTime.From(now).Date).Days;
        var distance = days switch
        {
            0 => Say(arabic, "today", "اليوم"),
            1 => Say(arabic, "tomorrow", "غدًا"),
            2 => Say(arabic, "in 2 days", "بعد يومين"),
            > 2 => Say(arabic, $"in {days} days", $"بعد {days} {(days <= 10 ? "أيام" : "يومًا")}"),
            _ => Say(arabic, "it has started", "بدأت")
        };
        return $"{DayAndTime(utc, arabic)} ({distance})";
    }

    public static string Time(DateTime utc, bool arabic)
    {
        var time = AmmanTime.From(utc);
        return arabic ? $"{time:h:mm} {(time.Hour < 12 ? "صباحًا" : "مساءً")}" : AmmanTime.Time(utc);
    }

    public static string Count(int count, string one, string? many = null) => $"{count} {(count == 1 ? one : many ?? one + "s")}";

    public static string Level(string level, bool arabic) =>
        arabic ? level switch { "Beginner" => "مبتدئ", "Intermediate" => "متوسط", "Advanced" => "متقدم", "AllLevels" => "كل المستويات", _ => level } : level == "AllLevels" ? "All levels" : level;

    public static string Short(string? text) => string.IsNullOrWhiteSpace(text) ? "–" : text.Length <= 220 ? text : text[..220].TrimEnd() + "…";

    // What the organizer wrote about a class. "ggggggg" says nothing, so he shows it to nobody and says so only when somebody asks.
    public static HobiFact About(string? text, bool arabic) => IsReadable(text)
        ? new("description", Short(text))
        : new("description", Say(arabic, "The organizer has not written a clear description yet", "لم يكتب المنظّم وصفًا واضحًا بعد"), OnlyIfAsked: true);

    public static bool IsReadable(string? text)
    {
        var words = (text ?? "").Split(' ', '\n').Where(word => word.Any(char.IsLetter)).ToList();
        return words.Count >= 4 && !words.Any(word => word.Length > 24 || System.Text.RegularExpressions.Regex.IsMatch(word, @"(\p{L})\1{3}"));
    }

    // Example: A, B and C
    public static string List(IReadOnlyList<string> names, bool arabic) => names.Count < 2 ? string.Concat(names.Select(Keep))
        : arabic ? string.Join(" و", names.Select(Keep)) : string.Join(", ", names.Take(names.Count - 1).Select(Keep)) + " and " + Keep(names[^1]);

    public static HobiFact Place(string delivery, string? address, bool arabic) =>
        new("place", delivery == "Online" ? Say(arabic, "Online", "عن بُعد") : string.IsNullOrWhiteSpace(address) ? Say(arabic, "To be confirmed", "يُحدَّد لاحقًا") : address);

    public static HobiFact Number(string key, int number, string? text = null) => new(key, text ?? number.ToString(), number, Adds: true);

    public static HobiFact Amount(string key, long fils, bool arabic, string? more = null) =>
        new(key, Money(fils, arabic) + (string.IsNullOrEmpty(more) ? "" : $" ({more})"), fils / 1000m, Adds: true, IsMoney: true);

    public static string Day(DateTime utc, bool arabic)
    {
        var time = AmmanTime.From(utc);
        return arabic ? $"{time.Day}/{time.Month}/{time.Year}" : time.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string Kind(string type, bool arabic) =>
        arabic ? type switch { "Class" => "دورة", "Event" => "فعالية", _ => "تدريب" } : type;

    private static readonly string[] ArabicDays = ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];
}
