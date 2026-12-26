using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.ViewModels.Site;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

public class ContactInquiriesController(ApplicationDbContext database, TimeProvider clock) : Controller
{
    // A page that was opened before the address changed still sends to the old one.
    [HttpPost("/Contact")]
    [HttpPost("/pages/contact/contact.html")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([FromBody] ContactInquiryForm? form, [FromQuery] string? from,
        CancellationToken token)
    {
        // A reply from an account can be short, such as "Yes".
        var shortest = from == "member" ? 2 : 10;
        if (form is null || !ModelState.IsValid || string.IsNullOrWhiteSpace(form.Message) || form.Message.Trim().Length < shortest)
            return BadRequest(new { message = $"Enter a message of at least {shortest} characters." });

        var body = form.Message.Trim();
        var topic = string.IsNullOrWhiteSpace(form.Topic) ? "General" : form.Topic.Trim();
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = accountId is null ? null : await database.UserProfiles.AsNoTracking()
            .Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => new { profile.UserId, profile.FullName, profile.IdentityUser.Email })
            .SingleOrDefaultAsync(token);
        var fromMember = from == "member";
        if (fromMember && accountId is null)
            return Unauthorized(new { message = "Sign in again to send this message from your account." });
        if (fromMember && (profile is null || string.IsNullOrWhiteSpace(profile.Email)))
            return BadRequest(new { message = "Your account is missing contact details. Use the public contact form." });

        var memberId = profile?.UserId;
        var name = (fromMember ? profile?.FullName : form.Name)?.Trim() ?? "";
        var email = (fromMember ? profile?.Email : form.Email)?.Trim() ?? "";
        if (!fromMember && (name.Length is < 2 or > 100 || email.Length is 0 or > 254 ||
            !new EmailAddressAttribute().IsValid(email)))
            return BadRequest(new { message = "Enter your name and a valid email address." });

        if (name.Length > 120 || email.Length > 256)
            return BadRequest(new { message = "Your account contact details are too long for the contact form." });
        var now = clock.GetUtcNow().UtcDateTime;
        var recent = now.AddMinutes(-2);

        // A double click or immediate retry should leave one inbox entry.
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.ContactMessages (UserId, SenderName, SenderEmail, SubjectOrTopic, Body, Status, SubmittedAt)
            SELECT {memberId}, {name}, {email}, {topic}, {body}, 'New', {now}
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.ContactMessages WITH (UPDLOCK, HOLDLOCK)
                WHERE SenderEmail = {email} AND SenderName = {name} AND Body = {body}
                    AND SubjectOrTopic = {topic} AND SubmittedAt >= {recent}
            )
            """, token);

        return NoContent();
    }
}
