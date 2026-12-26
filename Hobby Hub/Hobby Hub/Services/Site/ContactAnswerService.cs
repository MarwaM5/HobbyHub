using System.Net;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Email;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// What the administrator reads after sending: the message and whether it worked.
public record AnswerResult(bool Succeeded, string Message);

// Sends what the administrator writes. An organizer with an account gets it on the site first, then by email.
// Everyone else gets it by email only.
public class ContactAnswerService(ApplicationDbContext database, SmtpEmailSender email, IConfiguration configuration)
{
    private const string EmailFailed = "The email could not be sent. Check email delivery and try again.";
    private const string SavedAndSent = "Sent. The organizer sees it on HobbyHub and by email.";
    private const string SavedOnly = "The organizer sees it on HobbyHub, but the email could not be sent.";
    private const string AlreadySaved = "This message is already on the organizer’s HobbyHub page.";

    public static string? CheckText(string text) =>
        text.Length is < 5 or > 2000 ? "Write between 5 and 2000 characters." : null;

    public async Task<AnswerResult> AnswerAsync(int messageId, string text, Guid submissionId, HttpRequest request,
        CancellationToken token)
    {
        var message = await database.ContactMessages.AsNoTracking()
            .SingleOrDefaultAsync(row => row.MessageId == messageId, token);
        if (message is null) return new(false, "This message is no longer available.");

        // UserId was saved from the sender's login. A written email address alone doesn't prove who sent the message.
        var organizerId = await (from profile in database.UserProfiles
            join organizer in database.Organizers on profile.IdentityUserId equals organizer.IdentityUserId
            where profile.UserId == message.UserId && organizer.IsActive
            select (int?)organizer.OrganizerId).SingleOrDefaultAsync(token);
        var update = organizerId is null ? null : new OrganizerUpdate
        {
            OrganizerId = organizerId.Value, ContactMessageId = messageId, Kind = OrganizerUpdate.Answer,
            Text = text, SubmissionId = submissionId, CreatedAt = DateTime.UtcNow
        };
        return await SaveAndEmailAsync(update, message.SenderEmail, message.SenderName, "HobbyHub answered your message",
            text, update is null ? "" : "/organizer/messages", request, token);
    }

    public async Task<AnswerResult> WriteToOrganizerAsync(int requestId, string text, Guid submissionId, HttpRequest request,
        CancellationToken token)
    {
        var row = await ReadRequestAsync(requestId, token);
        if (row is null) return new(false, "This request is no longer available.");
        var update = row.AccountOrganizerId is null ? null : new OrganizerUpdate
        {
            OrganizerId = row.AccountOrganizerId.Value, RequestId = requestId, Kind = OrganizerUpdate.Message,
            Text = text, SubmissionId = submissionId, CreatedAt = DateTime.UtcNow
        };
        return await SaveAndEmailAsync(update, row.Email, row.Name, $"HobbyHub: {row.Title}", text,
            update is null ? "" : $"/organizer/activities/{requestId}", request, token);
    }

    // The request is already closed and saved, so a failed email is only mentioned.
    public async Task<string> EmailClosingAsync(int requestId, string text, HttpRequest request)
    {
        var row = await ReadRequestAsync(requestId, CancellationToken.None);
        if (text == "" || row is null) return "The request is closed.";
        var hasAccount = row.AccountOrganizerId is not null;
        var sent = await EmailAsync(row.Email, row.Name, $"HobbyHub: {row.Title}", text,
            hasAccount ? $"/organizer/activities/{requestId}" : "", request, CancellationToken.None);
        if (sent) return "The request is closed.";
        return hasAccount
            ? "The request is closed, but the email could not be sent. The organizer still sees it on HobbyHub."
            : "The request is closed, but the email could not be sent.";
    }

    private async Task<AnswerResult> SaveAndEmailAsync(OrganizerUpdate? update, string address, string name, string subject,
        string text, string path, HttpRequest request, CancellationToken token)
    {
        if (CheckText(text) is { } wrong) return new(false, wrong);
        if (update is null)
            return await EmailAsync(address, name, subject, text, path, request, token)
                ? new(true, "Your message was sent by email.") : new(false, EmailFailed);

        if (update.SubmissionId == Guid.Empty) return new(false, "Refresh the page and write your message again.");
        database.OrganizerUpdates.Add(update);
        try
        {
            await database.SaveChangesAsync(token);
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The same window was sent twice. Nothing is saved or emailed a second time.
            var isSame = await database.OrganizerUpdates.AnyAsync(saved => saved.SubmissionId == update.SubmissionId &&
                saved.Kind == update.Kind && saved.RequestId == update.RequestId &&
                saved.ContactMessageId == update.ContactMessageId && saved.Text == update.Text, token);
            return isSame ? new(true, AlreadySaved)
                : new(false, "A message was already sent from this window. Close it and open a new one.");
        }

        // The update is saved, so closing the browser now must not stop the email.
        return new(true, await EmailAsync(address, name, subject, text, path, request, CancellationToken.None)
            ? SavedAndSent : SavedOnly);
    }

    // The owner comes from the activity in the database, never from the browser.
    private Task<RequestContact?> ReadRequestAsync(int requestId, CancellationToken token) =>
        (from item in database.ActivityRequests.AsNoTracking()
         join activity in database.Activities on item.ActivityId equals activity.ActivityId
         where item.RequestId == requestId
         select new RequestContact(item.SubmitterEmail, item.SubmitterName, activity.Title,
             database.Organizers.Where(organizer => organizer.OrganizerId == activity.OrganizerId &&
                     organizer.IdentityUserId != null && organizer.IsActive)
                 .Select(organizer => (int?)organizer.OrganizerId).FirstOrDefault())).SingleOrDefaultAsync(token);

    private async Task<bool> EmailAsync(string address, string name, string subject, string text, string path,
        HttpRequest request, CancellationToken token)
    {
        var publicUrl = configuration["Accounts:PublicBaseUrl"];
        var site = string.IsNullOrWhiteSpace(publicUrl) ? $"{request.Scheme}://{request.Host}" : publicUrl.TrimEnd('/');
        var link = site + path;
        var plain = $"Hello {name},\n\n{text}\n\nHobbyHub\n{link}";
        // The text is encoded, so nothing in it can change the email.
        var html = AccountEmailTemplates.Message(link, WebUtility.HtmlEncode(name),
            WebUtility.HtmlEncode(text).Replace("\n", "<br>"));
        return await email.SendAsync(address, subject, plain, token, html);
    }

    // AccountOrganizerId is null when the organizer has no active account to read messages in.
    private record RequestContact(string Email, string Name, string Title, int? AccountOrganizerId);
}
