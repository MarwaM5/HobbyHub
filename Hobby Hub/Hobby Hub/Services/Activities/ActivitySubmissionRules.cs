using System.Text.RegularExpressions;
using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Activities;

namespace Hobby_Hub.Services.Activities;

public static class ActivitySubmissionRules
{
    public static readonly TimeZoneInfo Amman = TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman");

    public static string? Validate(ActivitySubmissionForm form)
    {
        if (!form.AcceptedTerms) return "Accept the activity terms before submitting.";
        if (form.Type is not ("Class" or "Event" or "Training") ||
            form.Level is not ("Beginner" or "Intermediate" or "Advanced" or "All levels") ||
            form.PreferredContact is not ("email" or "whatsapp" or "phone"))
            return "Choose the type, the level and how to contact you.";
        if (form.PriceJod is null or < 0 or > long.MaxValue / 1000m ||
            decimal.Round(form.PriceJod.Value, 3) != form.PriceJod)
            return "Enter a price with up to three decimal places.";
        if (form.Delivery == "inperson" && string.IsNullOrWhiteSpace(form.Location))
            return "Enter the place or the address.";
        if (form.Delivery == "inperson" && !VenuePlace.IsInJordan(form.Latitude, form.Longitude))
            return VenuePlace.Missing;
        if (form.Delivery == "online" && !ValidZoomMeeting(form))
            return "Enter a Zoom link that starts with https and the meeting number.";
        if (form.Delivery is not ("inperson" or "online"))
            return "Choose online or in person.";
        return form.PriceJod > 0 ? ValidatePayout(form) : null;
    }

    public static List<ActivitySession> MakeSessions(ActivitySubmissionForm form)
    {
        var sessions = new List<ActivitySession>();
        var days = form.EndDate.DayNumber - form.Date.DayNumber;
        if (form.Date.Year < 2000 || days is < 0 or > 729 || form.EndTime <= form.Time ||
            form.SessionDays.Count is < 1 or > 7 || form.SessionDays.Any(day => day is < 0 or > 6) ||
            !form.SessionDays.Contains((int)form.Date.DayOfWeek) || !form.SessionDays.Contains((int)form.EndDate.DayOfWeek))
            return sessions;

        for (var offset = 0; offset <= days; offset++)
        {
            var date = form.Date.AddDays(offset);
            if (!form.SessionDays.Contains((int)date.DayOfWeek)) continue;
            sessions.Add(new ActivitySession
            {
                StartsAt = ToUtc(date.ToDateTime(form.Time)),
                EndsAt = ToUtc(date.ToDateTime(form.EndTime))
            });
        }
        return sessions;
    }

    public static DateTime ToUtc(DateTime date) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(date, DateTimeKind.Unspecified), Amman);

    public static string ContactMethod(string method) => method switch
    {
        "phone" => "Phone",
        "whatsapp" => "WhatsApp",
        _ => "Email"
    };

    public static string? PayoutMethod(string? method) => method switch
    {
        "wallet" => "Wallet",
        "cliq" => "CliQ",
        "bank" => "Bank",
        _ => null
    };

    private static bool ValidZoomMeeting(ActivitySubmissionForm form)
    {
        return HasValidZoomDetails(form.ZoomUrl, form.ZoomMeetingId);
    }

    public static bool HasValidZoomDetails(string? url, string? meetingId)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var link) || link.Scheme != Uri.UriSchemeHttps ||
            link.UserInfo.Length > 0) return false;

        var host = link.IdnHost;
        return (host == "zoom.us" || host.EndsWith(".zoom.us", StringComparison.Ordinal) ||
                host == "zoom.com" || host.EndsWith(".zoom.com", StringComparison.Ordinal)) &&
            Regex.IsMatch(meetingId ?? "", @"\A[0-9]{9,11}\z");
    }

    internal static string? JordanianIban(string? input)
    {
        var normalized = input?.Replace(" ", "").ToUpperInvariant();
        return normalized is not null && Regex.IsMatch(normalized, @"^JO[0-9]{2}[A-Z0-9]{26}$") ? normalized : null;
    }

    private static string? ValidatePayout(ActivitySubmissionForm form)
    {
        if (form.PayoutMethod != "cliq") return "HobbyHub pays by CliQ only.";
        var iban = JordanianIban(form.PayoutIdentifier);
        if (iban is null) return "Enter a Jordanian IBAN that starts with JO.";
        return ValidateReceivingDetails(form.PayoutName, form.PayoutProvider, form.PayoutMethod, iban);
    }

    public static string? ValidateReceivingDetails(string? name, string? provider, string? method, string? accountNumber)
    {
        if (name?.Trim().Length is not >= 2 || provider?.Trim().Length is not >= 2)
            return "Enter the name on the account and the bank.";

        var identifier = accountNumber?.Trim() ?? "";
        if (method == "cliq" && Regex.IsMatch(identifier, @"^\+?[0-9]+$"))
            return Regex.IsMatch(identifier, @"^07[789][0-9]{7}$")
                ? null : "Use 10 digits starting with 077, 078 or 079.";

        var valid = method switch
        {
            "wallet" => Regex.IsMatch(identifier, @"^(?:(?:\+|00)962|0)?7[789][0-9]{7}$"),
            "bank" => Regex.IsMatch(identifier, @"^[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}$"),
            "cliq" => Regex.IsMatch(identifier, @"^[a-zA-Z0-9._@+-]{3,80}$"),
            _ => false
        };
        return valid ? null : "Check the account details.";
    }
}
