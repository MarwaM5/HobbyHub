using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Site;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController(ApplicationDbContext database, ContactAnswerService answers) : Controller
{
    [HttpGet("/admin/dashboard/messages")]
    public async Task<IActionResult> Messages(CancellationToken token)
    {
        var messages = await database.ContactMessages.AsNoTracking()
            .Where(message => message.Status != "Archived").OrderByDescending(message => message.MessageId)
            .Select(message => new
            {
                message,
                // What HobbyHub wrote to this organizer about the same subject, just before this message.
                Before = database.OrganizerUpdates.Where(update => update.Text != "" && !update.Text.StartsWith(ActivityChanges.Mark) && update.CreatedAt < message.SubmittedAt &&
                        database.Organizers.Any(organizer => organizer.OrganizerId == update.OrganizerId &&
                            database.UserProfiles.Any(profile => profile.UserId == message.UserId &&
                                profile.IdentityUserId == organizer.IdentityUserId)) &&
                        (database.ContactMessages.Any(asked => asked.MessageId == update.ContactMessageId &&
                             asked.SubjectOrTopic == message.SubjectOrTopic) ||
                         database.ActivityRequests.Any(request => request.RequestId == update.RequestId &&
                             database.Activities.Any(activity => activity.ActivityId == request.ActivityId &&
                                 activity.Title == message.SubjectOrTopic))))
                    .OrderByDescending(update => update.CreatedAt).Select(update => update.Text).FirstOrDefault(),
                FromOrganizer = database.Organizers.Any(organizer => organizer.IsActive &&
                    database.UserProfiles.Any(profile => profile.UserId == message.UserId &&
                        profile.IdentityUserId == organizer.IdentityUserId)),
                IsAnswered = database.OrganizerUpdates.Any(update => update.ContactMessageId == message.MessageId),
                Profile = database.UserProfiles.Where(profile => profile.UserId == message.UserId)
                    .Select(profile => new { profile.IdentityUserId, profile.ProfileImage }).FirstOrDefault()
            }).ToListAsync(token);
        return Json(messages.Select(row => new
        {
            Id = row.message.MessageId, Name = row.message.SenderName, Email = row.message.SenderEmail,
            Topic = row.message.SubjectOrTopic, Message = row.message.Body, SentAt = row.message.SubmittedAt,
            row.Before, IsNew = row.message.Status == "New", row.IsAnswered,
            // The section on the page: an organizer answering HobbyHub, an organizer asking, or the Contact page.
            Kind = !row.FromOrganizer ? "contact" : row.Before is not null ? "reply" : "organizer",
            Photo = ProfilePhotoStorage.AdminUrl(row.Profile?.IdentityUserId, row.Profile?.ProfileImage)
        }));
    }

    [HttpPost("/admin/messages/{id:int}/reply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, [FromBody] ContactAnswerInput? input, CancellationToken token)
    {
        var result = await answers.AnswerAsync(id, input?.Text?.Trim() ?? "", input?.SubmissionId ?? Guid.Empty, Request, token);
        return result.Succeeded ? Ok(new { message = result.Message }) : BadRequest(new { message = result.Message });
    }

    // The message leaves the list and stays in the database.
    [HttpPost("/admin/messages/{id:int}/archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, CancellationToken token)
    {
        var changed = await database.ContactMessages.Where(message => message.MessageId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Archived"), token);
        return changed == 1 ? NoContent() : NotFound(new { message = "This message is no longer available." });
    }

    [HttpPost("/admin/dashboard/messages/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromBody] ReadContactMessages? input, CancellationToken token)
    {
        if (!ModelState.IsValid || input is not { ThroughId: > 0 }) return BadRequest();
        await database.ContactMessages.Where(message => message.Status == "New" && message.MessageId <= input.ThroughId)
            .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Read"), token);
        var unread = await database.ContactMessages.CountAsync(message => message.Status == "New", token);
        return Json(new { unread });
    }
}

public record ReadContactMessages(int ThroughId);
public record ContactAnswerInput(string? Text, Guid SubmissionId);
