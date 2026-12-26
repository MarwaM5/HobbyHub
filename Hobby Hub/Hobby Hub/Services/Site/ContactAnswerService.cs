using System.Net;
using Hobby_Hub.Data;
using Hobby_Hub.Services.Email;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Sends what the administrator writes on the site to the person's email. Each method returns an error text, or null.
public class ContactAnswerService(ApplicationDbContext database, SmtpEmailSender email, IConfiguration configuration)
{
    public async Task<string?> AnswerAsync(int messageId, string? text, HttpRequest request, CancellationToken token)
    {
        var message = await database.ContactMessages.AsNoTracking()
            .SingleOrDefaultAsync(row => row.MessageId == messageId, token);
        if (message is null) return "This message is no longer available.";
        return await SendAsync(message.SenderEmail, message.SenderName, "HobbyHub answered your message", text, "", request, token);
    }

    public async Task<string?> WriteToOrganizerAsync(int requestId, string? text, HttpRequest request, CancellationToken token)
    {
        var row = await (from item in database.ActivityRequests.AsNoTracking()
            join activity in database.Activities on item.ActivityId equals activity.ActivityId
            where item.RequestId == requestId
            select new
            {
                item.SubmitterEmail, item.SubmitterName, activity.Title,
                HasAccount = database.Organizers.Any(organizer =>
                    organizer.OrganizerId == activity.OrganizerId && organizer.IdentityUserId != null)
            }).SingleOrDefaultAsync(token);
        if (row is null) return "This request is no longer available.";
        return await SendAsync(row.SubmitterEmail, row.SubmitterName, $"HobbyHub: {row.Title}", text,
            row.HasAccount ? $"/organizer/requests/{requestId}" : "", request, token);
    }

    private async Task<string?> SendAsync(string address, string name, string subject, string? text, string path,
        HttpRequest request, CancellationToken token)
    {
        text = text?.Trim() ?? "";
        if (text.Length is < 5 or > 2000) return "Write between 5 and 2000 characters.";

        var publicUrl = configuration["Accounts:PublicBaseUrl"];
        var site = string.IsNullOrWhiteSpace(publicUrl) ? $"{request.Scheme}://{request.Host}" : publicUrl.TrimEnd('/');
        var link = site + path;
        var plain = $"Hello {name},\n\n{text}\n\nHobbyHub\n{link}";
        // The text is encoded, so nothing in it can change the email.
        var html = AccountEmailTemplates.Message(link, WebUtility.HtmlEncode(name),
            WebUtility.HtmlEncode(text).Replace("\n", "<br>"));
        return await email.SendAsync(address, subject, plain, token, html)
            ? null : "The email could not be sent. Check email delivery and try again.";
    }
}
