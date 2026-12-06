using System.Security.Claims;
using System.Text.RegularExpressions;
using Hobby_Hub.Data;
using Microsoft.EntityFrameworkCore;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize]
public class MemberController(MemberOverviewService overview, ApplicationDbContext database) : Controller
{
    private static string PhotoDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HobbyHub", "ProfilePhotos");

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
        if (photo is null || !Regex.IsMatch(photo, @"^[a-f0-9]{32}\.(png|jpg)$"))
        {
            return NotFound();
        }

        var path = Path.Combine(PhotoDirectory, photo);
        if (!System.IO.File.Exists(path))
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, photo.EndsWith(".png") ? "image/png" : "image/jpeg");
    }

    [HttpGet("/pages/dashboard/dashboard.html")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    [HttpGet("/pages/profile/profile.html")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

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

        if (phone is not null && !Regex.IsMatch(phone, @"^07[0-9]{8}$"))
        {
            ModelState.AddModelError(nameof(phoneNumber), "Enter 10 digits starting with 07.");
        }

        string? imageExtension = null;
        if (profilePhoto is not null)
        {
            imageExtension = await GetPhotoExtensionAsync(profilePhoto, cancellationToken);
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

        string? newPhotoPath = null;
        try
        {
            if (profilePhoto is not null && imageExtension is not null)
            {
                Directory.CreateDirectory(PhotoDirectory);
                var fileName = Guid.NewGuid().ToString("N") + imageExtension;
                newPhotoPath = Path.Combine(PhotoDirectory, fileName);
                await using var output = System.IO.File.Create(newPhotoPath);
                await profilePhoto.CopyToAsync(output, cancellationToken);
                profile.ProfileImage = fileName;
            }

            await database.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newPhotoPath is not null)
            {
                System.IO.File.Delete(newPhotoPath);
            }

            throw;
        }
        TempData["ProfileMessage"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }

    private static async Task<string?> GetPhotoExtensionAsync(IFormFile photo, CancellationToken cancellationToken)
    {
        if (photo.Length < 8 || photo.Length > 2 * 1024 * 1024)
        {
            return null;
        }

        var header = new byte[8];
        await using var input = photo.OpenReadStream();
        await input.ReadExactlyAsync(header, cancellationToken);
        if (header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
        {
            return ".png";
        }

        return header[0] == 255 && header[1] == 216 && header[2] == 255 ? ".jpg" : null;
    }
}
