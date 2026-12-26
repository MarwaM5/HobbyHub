using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Hobby_Hub.Services.Activities;

public record PlaceFound(string Name, string Address, decimal Latitude, decimal Longitude);
public record PlaceAnswer(IReadOnlyList<PlaceFound> Places, string? Message = null);

// Finds a place for the organizer's map: from words, from coordinates, or from a Google Maps link.
// JordanPlaces answers first. Nominatim, a free online search, only adds what the file does not have.
// A search always finishes, even when the page has moved on. A cancelled one would stop Visual Studio with an exception.
public class PlaceSearchService(HttpClient http, JordanPlaces jordan, ILogger<PlaceSearchService> logger)
{
    public const string NotFound = "We don’t know this place yet. Click where it is on the map, and we keep the name you wrote.";
    public const string Outside = "This place is outside Jordan. Choose a place in Jordan.";
    public const string OutsideLink = "This link is for a place outside Jordan. Is it one of these?";
    public const string UnknownLink = "We couldn’t read this link. Write the name of the place instead.";

    public async Task<PlaceAnswer> FindAsync(string text, bool pressedSearch, string language)
    {
        text = text.Trim();
        if (GoogleMapsLink.InText(text) is { } link) return await FromLinkAsync(link, language);
        if (GoogleMapsLink.Coordinates(text) is { } point) return await AtAsync(point.Latitude, point.Longitude, language);
        // While someone types, only the file is used.
        return Answer(pressedSearch ? await SearchAsync(text, language) : jordan.Search(text, language));
    }

    // The street and the city of a point. The point is still good when nobody knows its street.
    public async Task<PlaceAnswer> AtAsync(decimal latitude, decimal longitude, string language)
    {
        if (!VenuePlace.IsInJordan(latitude, longitude)) return new([], Outside);
        var url = string.Create(CultureInfo.InvariantCulture,
            $"https://nominatim.openstreetmap.org/reverse?format=geocodejson&zoom=17&lat={latitude}&lon={longitude}&accept-language={language}");
        var online = await AskNominatimAsync(url, language);
        var address = online.Count > 0 ? online[0].Street : jordan.AddressNear(latitude, longitude, language);
        return new([new("", address, latitude, longitude)]);
    }

    private async Task<PlaceAnswer> FromLinkAsync(Uri link, string language)
    {
        if (!GoogleMapsLink.IsGoogle(link)) return new([], UnknownLink);
        if (GoogleMapsLink.IsShort(link))
        {
            if (await OpenShortLinkAsync(link) is not { } longLink) return new([], UnknownLink);
            link = longLink;
        }

        var name = GoogleMapsLink.PlaceName(link);
        if (GoogleMapsLink.Point(link) is { } point)
        {
            if (VenuePlace.IsInJordan(point.Latitude, point.Longitude))
            {
                var place = (await AtAsync(point.Latitude, point.Longitude, language)).Places[0];
                return new([place with { Name = name ?? "" }]);
            }
            if (name is null) return new([], Outside);
            // Google can open a branch in another country. The same name may exist in Jordan.
            var here = await SearchNameAsync(name, language);
            return here.Count == 0 ? new([], Outside) : new(here, OutsideLink);
        }
        return name is null ? new([], UnknownLink) : Answer(await SearchNameAsync(name, language));
    }

    // A shared link, such as maps.app.goo.gl/…, only tells the browser where the long link is.
    // We read that address and do not visit it.
    private async Task<Uri?> OpenShortLinkAsync(Uri link)
    {
        try
        {
            var secure = new UriBuilder(link) { Scheme = "https", Port = 443 }.Uri;
            using var response = await http.GetAsync(secure, HttpCompletionOption.ResponseHeadersRead);
            return response.Headers.Location is { IsAbsoluteUri: true } target && GoogleMapsLink.IsGoogle(target) ? target : null;
        }
        catch (Exception error) when (IsNoAnswer(error))
        {
            logger.LogWarning("Google did not open the short link: {Error}", error.GetType().Name);
            return null;
        }
    }

    private async Task<List<PlaceFound>> SearchAsync(string words, string language)
    {
        var known = jordan.Search(words, language);
        var online = await AskNominatimAsync("https://nominatim.openstreetmap.org/search?format=geocodejson&addressdetails=1&limit=6&countrycodes=jo" +
            $"&accept-language={language}&q={Uri.EscapeDataString(words)}", language);
        // Both can know the same shop, so a point that is very close with the same name is shown once.
        return known.Take(5).Concat(online.Select(found => found.Place)).DistinctBy(place => (place.Name, place.Address))
            .DistinctBy(place => (place.Name, Math.Round(place.Latitude, 2), Math.Round(place.Longitude, 2))).Take(8).ToList();
    }

    // A link from a phone holds "name, street, city". When the whole text finds nothing, the name alone is tried.
    private async Task<List<PlaceFound>> SearchNameAsync(string name, string language)
    {
        var places = await SearchAsync(name, language);
        var shortName = name.Split(',', '،')[0].Trim();
        return places.Count == 0 && shortName.Length > 1 && shortName != name ? await SearchAsync(shortName, language) : places;
    }

    private sealed record Found(PlaceFound Place, string Street);

    // Returns an empty list when the service is down or slow. The file still answers then.
    private async Task<List<Found>> AskNominatimAsync(string url, string language)
    {
        try
        {
            await using var stream = await http.GetStreamAsync(url);
            using var json = await JsonDocument.ParseAsync(stream);
            return json.RootElement.TryGetProperty("features", out var features)
                ? features.EnumerateArray().Select(feature => ReadPlace(feature, language)).OfType<Found>().ToList() : [];
        }
        catch (Exception error) when (IsNoAnswer(error))
        {
            logger.LogWarning("The online place search did not answer: {Error}", error.GetType().Name);
            return [];
        }
    }

    private static Found? ReadPlace(JsonElement feature, string language)
    {
        var details = feature.GetProperty("properties").GetProperty("geocoding");
        string? Read(string key) => details.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        var point = feature.GetProperty("geometry").GetProperty("coordinates");
        var (longitude, latitude) = (Math.Round(point[0].GetDecimal(), 6), Math.Round(point[1].GetDecimal(), 6));
        var street = Read("street") ?? (Read("type") == "street" ? Read("name") : null);
        var name = Read("name") ?? street;
        if (name is null || !VenuePlace.IsInJordan(latitude, longitude)) return null;

        string Join(params string?[] parts) => string.Join(language == "ar" ? "، " : ", ",
            parts.Where(part => !string.IsNullOrWhiteSpace(part)).Distinct());
        var area = Read("locality") ?? Read("district");
        var city = Read("city") ?? Read("county");
        return new(new(name, Join(street == name ? null : street, area, city), latitude, longitude), Join(street, area, city));
    }

    // The service is down, slow, or sent something that is not a list of places.
    private static bool IsNoAnswer(Exception error) => error is HttpRequestException or OperationCanceledException or IOException
        or JsonException or KeyNotFoundException or InvalidOperationException or FormatException;

    private static PlaceAnswer Answer(List<PlaceFound> places) => new(places, places.Count == 0 ? NotFound : null);
}

// Reads the point and the name inside a Google Maps link.
public static partial class GoogleMapsLink
{
    [GeneratedRegex(@"(?:https?://|(?:maps\.app\.)?goo\.gl/|(?:www\.|maps\.)?google\.[a-z.]{2,6}/)\S*", RegexOptions.IgnoreCase)] private static partial Regex LinkPattern();
    [GeneratedRegex(@"!3d(-?\d+\.\d+)!4d(-?\d+\.\d+)")] private static partial Regex PinPattern();
    [GeneratedRegex(@"[?&](?:q|query|ll|destination)=(-?\d+\.\d+),\s*(-?\d+\.\d+)")] private static partial Regex QueryPattern();
    [GeneratedRegex(@"/@(-?\d+\.\d+),(-?\d+\.\d+)")] private static partial Regex ViewPattern();
    [GeneratedRegex(@"^\s*\(?(-?\d{1,2}\.\d+)\s*[,\s]\s*(-?\d{1,3}\.\d+)\)?\s*$")] private static partial Regex CoordinatesPattern();
    [GeneratedRegex(@"/maps/(?:place|search)/([^/@?]+)")] private static partial Regex NamePattern();
    [GeneratedRegex(@"[?&](?:q|query)=([^&]+)")] private static partial Regex QueryNamePattern();
    [GeneratedRegex(@"^(?:www\.|maps\.)?google\.(?:com|jo|com\.[a-z]{2})$")] private static partial Regex HostPattern();

    // Phones often share "name + link" together, and some people copy the link without https.
    public static Uri? InText(string text)
    {
        var match = LinkPattern().Match(text);
        var link = match.Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? match.Value : "https://" + match.Value;
        return match.Success && Uri.TryCreate(link, UriKind.Absolute, out var uri) ? uri : null;
    }

    // The server opens only these two hosts, so nobody can use it to reach another address.
    public static bool IsShort(Uri link) => link.Host is "maps.app.goo.gl" or "goo.gl";
    public static bool IsGoogle(Uri link) => IsShort(link) || HostPattern().IsMatch(link.Host);

    public static (decimal Latitude, decimal Longitude)? Coordinates(string text) => Read(CoordinatesPattern().Match(text));

    // The pin of the place is exact. The middle of the view is used only when there is nothing better.
    public static (decimal Latitude, decimal Longitude)? Point(Uri link)
    {
        var text = Uri.UnescapeDataString(link.AbsoluteUri);
        return Read(PinPattern().Match(text)) ?? Read(QueryPattern().Match(text)) ??
            (PlaceName(link) is null ? Read(ViewPattern().Match(text)) : null);
    }

    public static string? PlaceName(Uri link)
    {
        var match = NamePattern().Match(link.AbsoluteUri);
        if (!match.Success) match = QueryNamePattern().Match(link.AbsoluteUri);
        if (!match.Success) return null;
        var name = Uri.UnescapeDataString(match.Groups[1].Value.Replace('+', ' ')).Trim();
        return name.Length is 0 or > 200 || Coordinates(name) is not null || name.Contains('°') ? null : name;
    }

    private static (decimal, decimal)? Read(Match match) =>
        match.Success && decimal.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) &&
        decimal.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
            ? (Math.Round(latitude, 6), Math.Round(longitude, 6)) : null;
}
