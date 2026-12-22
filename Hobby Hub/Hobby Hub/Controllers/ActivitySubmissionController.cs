using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Activities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

public class ActivitySubmissionController(ActivitySubmissionService submissions, ApplicationDbContext database,
    ActivityPreviewClock clock) : Controller
{
    [Authorize(Roles = AccountRoles.Organizer)]
    [HttpPost("/pages/partner/requests")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Submit(ActivitySubmissionForm form, CancellationToken cancellationToken)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null) return Forbid();
        var organizer = await database.Organizers.SingleOrDefaultAsync(
            row => row.IdentityUserId == accountId && row.IsActive, cancellationToken);
        if (organizer is null) return Forbid();

        form.Name = organizer.ContactName ?? organizer.BusinessName;
        form.Email = organizer.Email;
        form.Phone = organizer.Phone;
        form.BusinessName = organizer.BusinessName;
        form.PreferredContact = "email";
        foreach (var field in new[] { nameof(form.Name), nameof(form.Email), nameof(form.Phone), nameof(form.BusinessName) })
            ModelState.Remove(field);

        if (!TryValidateModel(form))
            return BadRequest(new { message = "Check your contact information and activity details." });

        var error = await submissions.SubmitAsync(form, organizer, cancellationToken);
        return error is null ? Ok() : BadRequest(new { message = error });
    }

    [HttpGet("/activity-covers/{key:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Cover(Guid key, CancellationToken cancellationToken)
    {
        var url = $"/activity-covers/{key:N}";
        var now = clock.UtcNow;
        var admin = User.IsInRole(AccountRoles.Admin);
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var accessible = await database.Activities.AnyAsync(activity => activity.CoverImage == url &&
            (admin || accountId != null && database.Organizers.Any(organizer =>
                organizer.IdentityUserId == accountId && organizer.OrganizerId == activity.OrganizerId && organizer.IsActive) ||
                activity.Status == "Published" &&
                (activity.PublishAt <= now && now < activity.BookingClosesAt && (accountId != null || activity.IsHomepageFeatured) ||
                accountId != null && (from enrollment in database.Enrollments
                    join profile in database.UserProfiles on enrollment.UserId equals profile.UserId
                    where enrollment.ActivityId == activity.ActivityId && enrollment.Status == "Confirmed" &&
                        profile.IdentityUserId == accountId
                    select enrollment.EnrollmentId).Any())), cancellationToken);
        var path = submissions.CoverPath(key);
        return accessible && System.IO.File.Exists(path) ? PhysicalFile(path, "image/jpeg") : NotFound();
    }
}
