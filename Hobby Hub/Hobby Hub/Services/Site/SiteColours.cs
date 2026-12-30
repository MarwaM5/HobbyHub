using System.Text.RegularExpressions;
using Hobby_Hub.ViewModels.Site;

namespace Hobby_Hub.Services.Site;

// The names of colours, and the rule that words must stay readable. The editor page has the same rule in website-editor.js.
public static class SiteColours
{
    // The smallest contrast that everyone can read (WCAG AA).
    private const double Readable = 4.5;

    private static readonly (string Words, string Hex)[] Names =
    [
        (@"\bnavy|كحلي", "#1B2A4A"), (@"\bburgundy|\bmaroon|خمري|عنابي|نبيتي", "#7A1F33"), (@"\bteal|turquoise|تركواز|فيروزي", "#0F766E"),
        (@"\bolive|زيتي|زيتوني", "#6B7A2F"), (@"\bbeige|\bcream|بيج|كريمي", "#F3E9D8"), (@"\bgold|ذهبي", "#B98A1E"),
        (@"\bblue|أزرق|ازرق|زرقا", "#1F5FA8"), (@"\bred\b|أحمر|احمر|حمرا", "#B3362B"), (@"\bgreen|أخضر|اخضر|خضرا", "#1E6B52"),
        (@"\bpurple|\bviolet|بنفسجي|موف", "#6D3FA0"), (@"\bpink|زهري|وردي", "#B83A78"), (@"\borange|برتقالي", "#C25A12"),
        (@"\byellow|أصفر|اصفر|صفرا", "#E0B02A"), (@"\bbrown|(^|\s|ال)بني(\s|$)", "#7A4A28"), (@"\bblack|أسود|اسود|سودا", "#1F1B18"),
        (@"\bwhite|أبيض|ابيض|بيضا", "#FFFFFF"), (@"\bgr[ae]y|رمادي|سكني", "#5F6368")
    ];

    public const string AnyName = "\\b(navy|burgundy|maroon|teal|turquoise|olive|beige|cream|gold|blue|red|green|purple|violet|pink|orange|yellow|brown|black|white|gr[ae]y)\\b|كحلي|خمري|عنابي|نبيتي|تركواز|فيروزي|زيتي|زيتوني|بيج|كريمي|ذهبي|[أا]?زرق|زرقا|[أا]?حمر|[أا]?خضر|خضرا|بنفسجي|موف|زهري|وردي|برتقالي|[أا]?صفر|[أا]?سود|سماوي|رمادي|سكني";

    // "dark blue" or "#1F5FA8". IsExact = the person wrote the code, so it is never changed.
    public static (string? Hex, bool IsExact) Find(string text)
    {
        if (Regex.Match(text, "#[0-9a-fA-F]{6}(?![0-9a-fA-F])") is { Success: true } code) return (code.Value.ToUpperInvariant(), true);
        // "Purple instead of green" and "بدل الأخضر بدي أزرق": the colour after "instead of" is the old one.
        var rest = Regex.Replace(text, @"(\bfrom|\binstead of|\brather than|بدال|بد[ّ]?ل|(?<=\s)من)\s+(the |ال?لون )?((dark|light) )?\S+", " ", RegexOptions.IgnoreCase);
        if (Names.Any(row => Has(rest, row.Words))) text = rest;
        if (Names.FirstOrDefault(row => Has(text, row.Words)).Hex is not { } hex) return (null, false);
        if (Has(text, @"\blight|\bpale|\bsky|فاتح|سماوي")) hex = Mix(hex, "#FFFFFF", 0.5);
        if (IsDark(text)) hex = Mix(hex, "#000000", 0.35);
        return (hex, false);
    }

    // A colour name gets the shade that fits its place: soft behind the page, strong enough under white words.
    public static string Fit(string hex, string place, SiteTheme theme, string text)
    {
        if (place == "background" && !IsDark(text) && Brightness(hex) < 0.8) return Mix(hex, "#FFFFFF", 0.88);
        // White can’t become a readable text here, so it stays white and the person is told why it does not fit.
        if (hex == "#FFFFFF") return hex;
        var other = place switch { "primary" => "#FFFFFF", "text" => theme.Background, _ => null };
        for (var step = 0; other is not null && step < 20 && Contrast(hex, other) < Readable; step++) hex = Mix(hex, "#000000", 0.1);
        return hex;
    }

    // Null = everybody can read the website with these colours.
    public static (string English, string Arabic)? Problem(SiteTheme theme) =>
        Contrast(theme.Text, theme.Background) < Readable ? ("The text would be hard to read on this background. Choose a darker text or a lighter background.", "ستصعب قراءة النص على هذه الخلفية. اختر نصًا أغمق أو خلفية أفتح.")
        : Contrast(theme.Primary, "#FFFFFF") < Readable ? ("White words would be hard to read on this main colour. Choose a darker one.", "ستصعب قراءة الكلمات البيضاء على هذا اللون الأساسي. اختر لونًا أغمق.")
        : null;

    public static double Contrast(string one, string two)
    {
        var (first, second) = (Brightness(one), Brightness(two));
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static double Brightness(string hex)
    {
        var parts = Parts(hex).Select(part => part / 255.0).Select(value => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4)).ToArray();
        return 0.2126 * parts[0] + 0.7152 * parts[1] + 0.0722 * parts[2];
    }

    // amount 0.2 = a little of the second colour in the first one.
    private static string Mix(string hex, string other, double amount) =>
        "#" + string.Concat(Parts(hex).Zip(Parts(other), (one, two) => ((int)Math.Round(one + (two - one) * amount)).ToString("X2")));

    private static int[] Parts(string hex) => [Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16)];
    private static bool IsDark(string text) => Has(text, @"\bdark|غامق|داكن");
    private static bool Has(string text, string words) => Regex.IsMatch(text, words, RegexOptions.IgnoreCase);
}
