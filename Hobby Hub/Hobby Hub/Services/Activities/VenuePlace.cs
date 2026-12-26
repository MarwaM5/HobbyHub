using System.Globalization;

namespace Hobby_Hub.Services.Activities;

// The pin of an activity on the map.
public static class VenuePlace
{
    public const string Missing = "Put the pin on the map, inside Jordan.";

    // A rectangle around Jordan. It stops a pin that was dropped in another part of the world by mistake.
    public static bool IsInJordan(decimal? latitude, decimal? longitude) =>
        latitude is >= 29.1m and <= 33.4m && longitude is >= 34.8m and <= 39.4m;

    // Google Maps opens the way to the pin. An older activity without a pin is searched by its written address.
    public static string MapLink(decimal? latitude, decimal? longitude, string address) =>
        latitude is null || longitude is null
            ? "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(address)
            : string.Create(CultureInfo.InvariantCulture,
                $"https://www.google.com/maps/dir/?api=1&destination={latitude},{longitude}");
}
