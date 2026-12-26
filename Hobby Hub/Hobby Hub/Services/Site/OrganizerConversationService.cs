using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Site;

// Puts what HobbyHub wrote and what the organizer wrote together. Messages with the same subject are one conversation,
// like emails. A message about an activity uses the title of the activity as its subject.
public class OrganizerConversationService(ApplicationDbContext database)
{
    public async Task<List<OrganizerConversation>> ReadAsync(Organizer organizer, CancellationToken token)
    {
        // Only messages sent while logged in to this organizer's account.
        var written = await (from message in database.ContactMessages.AsNoTracking()
            join profile in database.UserProfiles on message.UserId equals profile.UserId
            where profile.IdentityUserId == organizer.IdentityUserId
            select message).ToListAsync(token);
        var updates = await database.OrganizerUpdates.AsNoTracking()
            .Where(update => update.OrganizerId == organizer.OrganizerId && !update.Text.StartsWith(ActivityChanges.Mark)).ToListAsync(token);
        var titles = await (from request in database.ActivityRequests
            join activity in database.Activities on request.ActivityId equals activity.ActivityId
            where activity.OrganizerId == organizer.OrganizerId
            select new { request.RequestId, activity.Title }).ToDictionaryAsync(row => row.RequestId, row => row.Title, token);
        var subjects = written.ToDictionary(message => message.MessageId, message => message.SubjectOrTopic);

        var lines = new List<OrganizerMessageLine>();
        foreach (var message in written)
            lines.Add(new OrganizerMessageLine(message.SubjectOrTopic, message.Body, message.SubmittedAt, null));
        foreach (var update in updates)
        {
            var subject = update.RequestId is { } requestId
                ? titles.GetValueOrDefault(requestId) : subjects.GetValueOrDefault(update.ContactMessageId ?? 0);
            if (subject is not null) lines.Add(new OrganizerMessageLine(subject, update.Text, update.CreatedAt, update));
        }

        return lines.GroupBy(line => line.Subject, StringComparer.OrdinalIgnoreCase)
            .Select(group => new OrganizerConversation(group.Key, group.OrderBy(line => line.At).ToList()))
            .OrderByDescending(conversation => conversation.Lines[^1].At).ToList();
    }
}
