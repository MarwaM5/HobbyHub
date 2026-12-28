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

        return ProfilePhotoStorage.Send(this, path);
    }

    // No address is written here, so the default route in Program.cs opens it: /Member/Dashboard, /Member/Profile and /Member/Receipt/5.
    [HttpGet]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    // One saved hobby: how to start, its classes, its community and the member's goal. Example: /Member/Hobby/pottery
    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    public async Task<IActionResult> Hobby(string? id, [FromServices] MemberHobbyService hobbies,
        [FromServices] CommunityService communities, CancellationToken token)
    {
        var memberId = await communities.MemberIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier), token);
        if (id is null || memberId is null) return NotFound();
        var hobby = await hobbies.GetAsync(id, memberId.Value, token);
        return hobby is null ? NotFound() : View(hobby);
    }

    // The printable receipt of the member's own paid booking.
    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    public async Task<IActionResult> Receipt(int id, [FromServices] InvoicePaperService papers, CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
        if (userId is null) return NotFound();
        var paper = await papers.BookingReceiptAsync(id, userId, token);
        return paper is null ? NotFound() : View("Receipt", paper);
    }

    // A page that was open before the change still sends the form to the old address.
    [HttpPost("/Member/Profile")]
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
