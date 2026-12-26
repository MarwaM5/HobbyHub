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
        var html = $"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
            <body style="margin:0;background:#FFF8F1;color:#332E2A;font:16px/1.5 Arial,sans-serif;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                <tr><td align="center" style="padding:24px 12px;">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#fff;border:1px solid #ead9cb;border-radius:16px;text-align:left;">
                    <tr><td style="padding:24px;background:#FCE9DC;border-radius:16px 16px 0 0;">
                      <p style="margin:0 0 8px;color:#3a342e;font:bold 22px Georgia,serif;">Hobby<span style="color:#1f6b50;">Hub</span></p>
                      <h1 style="margin:0;font-size:25px;line-height:1.25;overflow-wrap:anywhere;">{H(title)}</h1>
                      <p style="margin:8px 0 0;color:#69594f;font-size:14px;">Activity offer · Version {offer.VersionNumber}</p>
                    </td></tr>
                    <tr><td style="padding:24px;">
                      <p style="margin:0 0 16px;overflow-wrap:anywhere;">Hello {H(request.SubmitterName)}, here are the proposed terms for your activity.</p>
                      <table aria-label="Offer details" width="100%" cellspacing="0" cellpadding="0" style="table-layout:fixed;">
                        {rows}
                      </table>
                      <div style="margin:20px 0;padding:14px;background:#edf2e8;border-radius:8px;overflow-wrap:anywhere;">
                        <strong>Publishing fee, paid once: {H(Jod(fees))}</strong>
                        <p style="margin:4px 0 0;font-size:14px;">{H(receiving)}</p>
                      </div>
                      <p style="margin:0;font-size:14px;">{H(reply)}</p>
                    </td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
        return (plainText, html);
    }

    private static string H(string value) => WebUtility.HtmlEncode(value);

    private static string Amman(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), ActivitySubmissionRules.Amman)
        .ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    private static string Jod(long fils) => "JOD " + (fils / 1000m).ToString("0.000", CultureInfo.InvariantCulture);
}
