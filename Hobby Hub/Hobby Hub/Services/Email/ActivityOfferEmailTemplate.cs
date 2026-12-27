using System.Globalization;
using System.Net;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;

namespace Hobby_Hub.Services.Email;

public static class ActivityOfferEmailTemplate
{
    public static (string PlainText, string Html) Render(ActivityRequest request, ActivityOffer offer, string title)
    {
        var fees = offer.ListingFeeFils + offer.HomepageFeeFils;
        var details = new (string Label, string Value)[]
        {
            ("Organizer", request.SubmittedBusinessName),
            ("Shown on HobbyHub from (Amman)", Amman(offer.PublishAt)),
            ("Bookings close (Amman)", Amman(offer.BookingClosesAt)),
            ("Shown on the homepage", offer.IsHomepageFeatured ? "Included" : "Not included"),
            ("Ticket price", offer.TicketPriceFils == 0 ? "Free" : Jod(offer.TicketPriceFils)),
            ("HobbyHub keeps from each ticket", offer.CommissionPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%"),
            ("Fee for the Activities page", Jod(offer.ListingFeeFils)),
            ("Fee for the homepage", Jod(offer.HomepageFeeFils))
        };
        var receiving = fees > 0
            ? $"Pay HobbyHub: {offer.ReceivingAccountName} · {offer.ReceivingMethod} · {offer.ReceivingProvider} · {offer.ReceivingAccountNumber}"
            : "There is nothing to pay before publishing.";
        var reply = $"Reply before {Amman(offer.PublishAt)} (Amman) to confirm, request changes, or decline this offer. Include the offer version in your reply.";
        var plainDetails = string.Join("\n", details.Select(row => $"{row.Label}: {row.Value}"));
        var plainText = $"""
            Hello {request.SubmitterName},

            Here is version {offer.VersionNumber} of your HobbyHub activity offer.

            Activity: {title}
            {plainDetails}
            Publishing fee, paid once: {Jod(fees)}
            {receiving}

            {reply}
            """;

        var rows = string.Concat(details.Select(row => $"""
            <tr>
              <th scope="row" width="42%" style="padding:9px 8px 9px 0;border-bottom:1px solid #ead9cb;text-align:left;vertical-align:top;color:#69594f;font-size:14px;">{H(row.Label)}</th>
              <td style="padding:9px 0;border-bottom:1px solid #ead9cb;vertical-align:top;overflow-wrap:anywhere;font-size:14px;">{H(row.Value)}</td>
            </tr>
            """));
        var html = EmailLayout.Page(EmailLayout.IslandsPicture, "Hobby islands above the clouds", H(title),
            EmailLayout.Text($"Hello {H(request.SubmitterName)}, here are the terms we propose for your activity. This is version {offer.VersionNumber}.") + $"""
            <table aria-label="Offer details" width="100%" cellspacing="0" cellpadding="0" style="table-layout:fixed;">
              {rows}
            </table>
            <div style="margin:20px 0;padding:16px 18px;background:#fff3dc;border:2px dashed #d9a441;border-radius:16px;overflow-wrap:anywhere;">
              <strong style="font-size:17px;">Publishing fee, paid once: {H(Jod(fees))}</strong>
              <p style="margin:4px 0 0;font-size:14px;">{H(receiving)}</p>
            </div>
            """, H(reply));
        return (plainText, html);
    }

    private static string H(string value) => WebUtility.HtmlEncode(value);

    private static string Amman(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), ActivitySubmissionRules.Amman)
        .ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    private static string Jod(long fils) => "JOD " + (fils / 1000m).ToString("0.000", CultureInfo.InvariantCulture);
}
