using Hobby_Hub.Data;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Saves a message to the HobbyHub team. The Contact page and Hobi use the same method.
public class ContactMessageService(ApplicationDbContext database, TimeProvider clock)
{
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
