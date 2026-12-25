using System.Globalization;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Site;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hobby_Hub.Services.Site;

// Small texts that several workspace pages write in the same way.
public static class WorkspaceText
{
    public static IHtmlContent Icon(this IHtmlHelper html, string name) => new HtmlString(
        $"<svg class=\"ic\" aria-hidden=\"true\"><use href=\"/shared/assets/icons/workspace.svg#{name}\"></use></svg>");

    public static string Money(long fils) => "JOD " + (fils / 1000m).ToString("N3", CultureInfo.InvariantCulture);

    // For lines of an invoice, where a commission is taken away.
    public static string Amount(long fils) => fils < 0 ? "− " + Money(-fils) : Money(fils);

    public static DateTime ToAmman(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), ActivitySubmissionRules.Amman);

    public static string Day(DateTime utc) => ToAmman(utc).ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    public static string DayAndTime(DateTime utc) => ToAmman(utc).ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    public static string Picture(string hobbySlug) => $"/animation/assets/hobbies/{hobbySlug.ToLowerInvariant()}.webp";

    public static string Greeting() => ToAmman(DateTime.UtcNow).Hour switch
    {
        < 12 => "Good morning",
        < 17 => "Good afternoon",
        _ => "Good evening"
    };

    // What happens now, from the side that reads it.
    public static string NextStep(WorkspaceActivityRow row, bool admin)
    {
        if (row.Stage is null) return "The offer was declined";
        if (row.IsFinished) return "The last session has ended";
        if (row.IsLive) return "Open for booking";
        if (row.IsExpired) return admin ? "The offer expired. Update the dates" : "The offer expired. HobbyHub updates the dates";
        return row.ReviewStatus switch
        {
            "Review" => admin ? "Review and prepare an offer" : "HobbyHub is checking the details",
            "ChangesRequested" => admin ? "Change the offer" : "HobbyHub is changing the offer",
            "AwaitingReply" when !row.OfferSent => admin ? "Send the offer" : "HobbyHub is preparing your offer",
            "AwaitingReply" => admin ? "Waiting for the organizer’s reply" : "Reply to your offer",
            "AwaitingFees" => admin ? "Waiting for the publishing fee" : "Pay the publishing fee",
            _ => admin ? "Schedule the activity" : "HobbyHub is scheduling the activity"
        };
    }

    public static string Button(WorkspaceActivityRow row, bool admin)
    {
        if (admin ? !row.NeedsAdmin : !row.NeedsOrganizer) return "View";
        if (!admin) return row.Stage == 1 ? "Reply" : "Pay";
        if (row.IsExpired) return "Update dates";
        return row.ReviewStatus switch
        {
            "ReadyToPublish" => "Schedule",
            "ChangesRequested" => "Change offer",
            "AwaitingReply" => "Send offer",
            _ => "Review"
        };
    }
}
