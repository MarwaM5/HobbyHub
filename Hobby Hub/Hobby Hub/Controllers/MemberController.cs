using System.Security.Claims;
using Hobby_Hub.Data;
using Microsoft.EntityFrameworkCore;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize]
public class MemberController(MemberOverviewService overview, ApplicationDbContext database) : Controller
{
    [HttpGet("/pages/profile/photo")]
    public async Task<IActionResult> ProfilePhoto(CancellationToken cancellationToken)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var photo = await database.UserProfiles.AsNoTracking()
            .Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => profile.ProfileImage)
            .SingleOrDefaultAsync(cancellationToken);
        return PhotoResult(photo);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpGet("/communities/{slug}/avatars/{authorId:int}")]
    public async Task<IActionResult> CommunityAvatar(string slug, int authorId,
        [FromServices] CommunityService communities, CancellationToken token)
    {
        var memberId = await communities.MemberIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier), token);
        if (memberId is null) return NotFound();
        return PhotoResult(await communities.AvatarAsync(slug, memberId.Value, authorId, token));
    }

    private IActionResult PhotoResult(string? photo)
    {
        var path = ProfilePhotoStorage.ExistingPath(photo);
        if (path is null) return NotFound();

        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, path.EndsWith(".png") ? "image/png" : "image/jpeg");
    }

    [HttpGet("/pages/dashboard/dashboard.html")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    [HttpGet("/pages/profile/profile.html")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    // The printable receipt of the member's own paid booking.
    [Authorize(Roles = AccountRoles.User)]
    [HttpGet("/pages/profile/receipts/{enrollmentId:int}")]
    public async Task<IActionResult> Receipt(int enrollmentId, [FromServices] InvoicePaperService papers, CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (userId is null) return NotFound();
        var paper = await papers.BookingReceiptAsync(enrollmentId, userId, token);
        if (paper is null) return NotFound();
        ViewData["Back"] = "/pages/profile/profile.html#myEnrollments";
        return View("InvoicePaper", paper);
    }

    [HttpPost("/pages/profile/profile.html")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> SaveProfile(string? fullName, string? phoneNumber, IFormFile? profilePhoto,
        CancellationToken cancellationToken)
    {
        var name = fullName?.Trim();
        var phone = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        if (name is null || name.Length < 2 || name.Length > 120)
        {
            ModelState.AddModelError(nameof(fullName), "Enter a name between 2 and 120 characters.");
        }

        if (phone is not null && !JordanianMobile.IsValid(phone))
        {
            ModelState.AddModelError(nameof(phoneNumber), JordanianMobile.ErrorMessage);
        }

        string? imageExtension = null;
        if (profilePhoto is not null)
        {
            imageExtension = await ProfilePhotoStorage.GetExtensionAsync(profilePhoto, cancellationToken);
            if (imageExtension is null)
            {
                ModelState.AddModelError(nameof(profilePhoto), "Choose a JPG or PNG image up to 2 MB.");
            }
        }

        if (!ModelState.IsValid)
        {
            ViewData["AttemptedName"] = name ?? "";
            ViewData["AttemptedPhone"] = phone ?? "";
            return View("Profile", await overview.GetAsync(User, cancellationToken));
        }

        var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = await database.UserProfiles.Include(item => item.IdentityUser).SingleOrDefaultAsync(
            item => item.IdentityUserId == identityId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        profile.FullName = name!;
        if (profile.IdentityUser.PhoneNumber != phone)
        {
            profile.IdentityUser.PhoneNumber = phone;
            profile.IdentityUser.PhoneNumberConfirmed = false;
        }

        await ProfilePhotoStorage.SaveChangesAsync(database, profile, profilePhoto, imageExtension, cancellationToken);
        TempData["ProfileMessage"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }
}
