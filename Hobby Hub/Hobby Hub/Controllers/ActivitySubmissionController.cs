using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.ViewModels.Activities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

public class ActivitySubmissionController(ActivitySubmissionService submissions, ApplicationDbContext database,
    ActivityPreviewClock clock) : Controller
{
    [HttpPost("/pages/partner/requests")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Submit(ActivitySubmissionForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { message = "Check your contact information and activity details." });

        var error = await submissions.SubmitAsync(form, cancellationToken);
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
            (admin || activity.Status == "Published" &&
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
