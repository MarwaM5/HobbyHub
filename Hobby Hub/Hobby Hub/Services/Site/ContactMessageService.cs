using Hobby_Hub.Data;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// The messages to the HobbyHub team. The Contact page, the administrator's inbox and Hobi use the same methods.
public class ContactMessageService(ApplicationDbContext database, TimeProvider clock)
{
    // The message leaves the list and stays in the database. Zero = it is not there.
    public Task<int> ArchiveAsync(int messageId, CancellationToken token) => database.ContactMessages.Where(message => message.MessageId == messageId)
        .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Archived"), token);

    public Task<int> MarkReadAsync(int throughId, CancellationToken token) => database.ContactMessages.Where(message => message.Status == "New" && message.MessageId <= throughId)
        .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Read"), token);

    public Task SaveAsync(int? memberId, string name, string email, string topic, string body, CancellationToken token)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var recent = now.AddMinutes(-2);

        // A double click or immediate retry should leave one inbox entry.
        return database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.ContactMessages (UserId, SenderName, SenderEmail, SubjectOrTopic, Body, Status, SubmittedAt)
            SELECT {memberId}, {name}, {email}, {topic}, {body}, 'New', {now}
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.ContactMessages WITH (UPDLOCK, HOLDLOCK)
                WHERE SenderEmail = {email} AND SenderName = {name} AND Body = {body}
                    AND SubjectOrTopic = {topic} AND SubmittedAt >= {recent}
            )
            """, token);
    }
}
