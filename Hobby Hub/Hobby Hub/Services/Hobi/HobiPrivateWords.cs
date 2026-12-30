using System.Text.RegularExpressions;

namespace Hobby_Hub.Services.Hobi;

// A phone number or email that somebody writes in the chat stays on HobbyHub. The model reads [phone] or [email] in its place.
public static class HobiPrivateWords
{
    private const string Digit = "[0-9٠-٩]";
    private static readonly Regex Phone = new($@"(?<!{Digit})(\+|00)?({Digit}[\s-]?){{9,14}}(?!{Digit})");
    private static readonly Regex Email = new(@"[\w.+-]+@[\w-]+(\.[\w-]+)+");

    // An email that is not complete, such as "rana@gmail", is private too.
    private static readonly Regex AlmostEmail = new(@"[^\s,،;()]+@[^\s,،;()]*|@[^\s,،;()]+");

    public static string Hide(string text) => Phone.Replace(AlmostEmail.Replace(Email.Replace(text, "[email]"), "[email]"), match => "[phone]" + (char.IsWhiteSpace(match.Value[^1]) ? " " : ""));

    // Puts the real words back before the website saves them.
    public static string Restore(string text, string written)
    {
        foreach (var (mark, words) in new[] { ("[email]", Email), ("[phone]", Phone) })
            foreach (Match match in words.Matches(mark == "[phone]" ? Email.Replace(written, "") : written))
                if (text.IndexOf(mark, StringComparison.Ordinal) is >= 0 and var at) text = text[..at] + match.Value.Trim() + text[(at + mark.Length)..];
        return text;
    }

    public static string? EmailIn(string written) => Email.Matches(written).LastOrDefault()?.Value.Trim('.');

    // Example: +962 79 123 4567 and ٠٧٩١٢٣٤٥٦٧ become 0791234567. Null = no number was written.
    public static string? PhoneIn(string written)
    {
        if (Phone.Matches(Email.Replace(written, "")).LastOrDefault() is not { } match) return null;
        var digits = string.Concat(match.Value.Where(char.IsDigit).Select(digit => (int)char.GetNumericValue(digit)));
        return digits.StartsWith("00962") ? "0" + digits[5..] : digits.StartsWith("962") ? "0" + digits[3..] : digits;
    }
}
