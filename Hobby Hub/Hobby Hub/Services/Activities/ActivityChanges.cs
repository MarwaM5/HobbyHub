using System.Text.Encodings.Web;
using System.Text.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Site;

namespace Hobby_Hub.Services.Activities;

public record ActivityChange(string Field, string Before, string After);

// What the administrator changed in a request, so the organizer sees it before answering the offer.
// Each edit is one row in OrganizerUpdates. Its text starts with Mark, so it is never shown as a written message.
public static class ActivityChanges
{
    public const string Mark = "changes:";
    public const string Description = "Description";

    // The fields that the administrator can edit, written the way the organizer reads them.
    public static Dictionary<string, string> Read(Activity activity) => new()
    {
        ["Name"] = activity.Title,
        [Description] = activity.Description,
        ["Price"] = activity.TicketPriceFils > 0 ? WorkspaceText.Money(activity.TicketPriceFils) : "Free",
        ["Seats"] = activity.Capacity.ToString(),
        ["Shown from"] = WorkspaceText.DayAndTime(activity.PublishAt),
        ["Bookings close"] = WorkspaceText.DayAndTime(activity.BookingClosesAt),
        ["Shown on the homepage"] = activity.IsHomepageFeatured ? "Yes" : "No"
    };

    // A description is long, so only the fact that it changed is saved. The new one is on the page.
    public static List<ActivityChange> Compare(Dictionary<string, string> before, Dictionary<string, string> after) =>
        before.Where(field => field.Value != after[field.Key])
            .Select(field => field.Key == Description ? new ActivityChange(Description, "", "")
                : new ActivityChange(field.Key, field.Value, after[field.Key])).ToList();

    public static string ToText(List<ActivityChange> changes) => Mark + JsonSerializer.Serialize(changes, Options);

    // Several edits become one list: the first value, the last value, and nothing for a field that went back.
    public static List<ActivityChange> Merge(IEnumerable<string> textsFromOldest) =>
        textsFromOldest.SelectMany(text => JsonSerializer.Deserialize<List<ActivityChange>>(text[Mark.Length..]) ?? [])
            .GroupBy(change => change.Field)
            .Select(group => new ActivityChange(group.Key, group.First().Before, group.Last().After))
            .Where(change => change.Field == Description || change.Before != change.After).ToList();

    // Arabic letters are saved as they are, so the text stays short.
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}
