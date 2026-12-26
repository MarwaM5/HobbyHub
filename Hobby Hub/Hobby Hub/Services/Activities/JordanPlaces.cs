using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Hobby_Hub.Services.Activities;

// About 20,000 places, streets and areas of Jordan, saved in Data/Places/jordan-places.json.
// They come from OpenStreetMap. The search works from this file, so it is fast and needs no other service.
public class JordanPlaces(IWebHostEnvironment environment)
{
    // The file is read once, at the first search.
    private readonly Lazy<List<Entry>> entries = new(() => Read(Path.Combine(environment.ContentRootPath, "Data", "Places", "jordan-places.json")));

    // Rank 0 is a city, and rank 4 is a shop or an office. Lower ranks come first.
    private sealed record Entry(string English, string Arabic, string EnglishAddress, string ArabicAddress,
        decimal Latitude, decimal Longitude, int Rank, string[] NameWords, string[] AddressWords);

    public List<PlaceFound> Search(string text, string language, int count = 8)
    {
        var words = Words(text);
        if (words.Length == 0) return [];
        var found = Match(words, (word, start) => word.StartsWith(start, StringComparison.Ordinal));
        // Weibdeh and Webdeh are the same place, so one different letter is accepted when nothing else fits.
        if (found.Count == 0) found = Match(words, IsAlmost);
        return found.OrderBy(match => match.Score).ThenBy(match => StartsWith(match.Entry, words) ? 0 : 1).ThenBy(match => match.Entry.Rank).ThenBy(match => match.Entry.NameWords.Length)
            .Select(match => Place(match.Entry, language))
            .DistinctBy(place => (place.Name, place.Address)).Take(count).ToList();
    }

    // The address of the closest known place, for the times when the online service does not answer.
    public string AddressNear(decimal latitude, decimal longitude, string language)
    {
        // One degree of longitude is shorter than one of latitude in Jordan, so it counts less.
        double Distance(Entry entry) => Math.Pow((double)(entry.Latitude - latitude), 2) + Math.Pow((double)(entry.Longitude - longitude) * 0.85, 2);
        var closest = entries.Value.Where(entry => entry.Rank >= 2).MinBy(Distance);
        const double about400Meters = 0.0036;
        return closest is not null && Distance(closest) < about400Meters * about400Meters ? Place(closest, language).Address : "";
    }

    // Every written word must fit. A fit in the name is better than a fit in the address.
    private List<(Entry Entry, int Score)> Match(string[] words, Func<string, string, bool> fits)
    {
        var found = new List<(Entry, int)>();
        foreach (var entry in entries.Value)
        {
            var score = 0;
            foreach (var word in words)
            {
                if (entry.NameWords.Contains(word)) continue;
                if (entry.NameWords.Any(name => fits(name, word))) score += 1;
                else if (entry.AddressWords.Any(name => fits(name, word))) score += 3;
                else { score = -1; break; }
            }
            // At least one word must be in the name. "Amman" alone must not return every shop in Amman.
            if (score >= 0 && score < words.Length * 3) found.Add((entry, score));
        }
        return found;
    }

    private static bool StartsWith(Entry entry, string[] words) => new[] { entry.English, entry.Arabic }
        .Any(name => string.Join(' ', Words(name)).StartsWith(string.Join(' ', words), StringComparison.Ordinal));

    private static PlaceFound Place(Entry entry, string language)
    {
        var arabic = language == "ar";
        string Choose(string first, string second) => first.Length > 0 ? first : second;
        return new(arabic ? Choose(entry.Arabic, entry.English) : Choose(entry.English, entry.Arabic),
            arabic ? Choose(entry.ArabicAddress, entry.EnglishAddress) : Choose(entry.EnglishAddress, entry.ArabicAddress),
            entry.Latitude, entry.Longitude);
    }

    // Makes different spellings equal: capital letters, accents, أ and ا, ة and ه, and the word "the" (al, el, ال).
    public static string[] Words(string text)
    {
        var letters = new StringBuilder();
        foreach (var letter in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark || letter is '\'' or '’' or '‘' or '`' or 'ـ') continue;
            letters.Append(letter switch { 'ة' => 'ه', 'ى' => 'ي', 'ٱ' => 'ا', _ => char.IsLetterOrDigit(letter) ? letter : ' ' });
        }
        return letters.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word is not ("al" or "el" or "the"))
            .Select(word => word.Length > 4 && word.StartsWith("ال") ? word[2..] : word).Distinct().ToArray();
    }

    // True when one letter was added, removed or changed, or when one word is inside the other. Short words must be exact.
    private static bool IsAlmost(string name, string word)
    {
        if (word.Length < 5 || name.Length < 5) return false;
        if (word.Contains(name) || name.Contains(word)) return true;
        if (Math.Abs(name.Length - word.Length) > 1) return false;
        var start = 0;
        while (start < name.Length && start < word.Length && name[start] == word[start]) start++;
        var end = 0;
        while (end < name.Length - start && end < word.Length - start && name[^(end + 1)] == word[^(end + 1)]) end++;
        return Math.Max(name.Length, word.Length) - start - end <= 1;
    }

    // Each line of the file is: English name, Arabic name, English address, Arabic address, latitude, longitude, rank.
    private static List<Entry> Read(string path)
    {
        using var file = File.OpenRead(path);
        using var json = JsonDocument.Parse(file);
        return json.RootElement.EnumerateArray().Select(row =>
        {
            string Text(int column) => row[column].GetString() ?? "";
            return new Entry(Text(0), Text(1), Text(2), Text(3), row[4].GetDecimal(), row[5].GetDecimal(), row[6].GetInt32(),
                Words(Text(0) + " " + Text(1)), Words(Text(2) + " " + Text(3)));
        }).ToList();
    }
}
