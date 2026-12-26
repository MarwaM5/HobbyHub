using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
public class UsersController(ApplicationDbContext database, UserManager<ApplicationUser> users,
    AdminAccountService accounts, MemberAccountStatusService accountStatus, IConfiguration configuration) : Controller
{
    [HttpGet("/admin/users/users.html")]
    public IActionResult Index() => View("~/Areas/Admin/Views/Pages/Users.cshtml");

    [HttpGet("/admin/users/accounts")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var members = await users.GetUsersInRoleAsync(AccountRoles.User);
        var memberIds = members.Select(user => user.Id).ToList();
        var profiles = await database.UserProfiles.AsNoTracking()
            .Where(profile => memberIds.Contains(profile.IdentityUserId))
            .OrderBy(profile => profile.FullName)
            .Select(profile => new
            {
                id = profile.IdentityUserId,
                name = profile.FullName,
                email = profile.IdentityUser.Email,
                phoneNumber = profile.IdentityUser.PhoneNumber,
                profile.ProfileImage,
                joinedAt = profile.CreatedAt.ToString("yyyy-MM-dd"),
                status = profile.IdentityUser.LockoutEnd == ApplicationUser.DisabledUntil ? "deactivated" :
                    profile.IdentityUser.MustChangePassword || !profile.IdentityUser.EmailConfirmed ? "pending" : "active"
            }).ToListAsync(cancellationToken);

        return Json(profiles.Select(profile => new
        {
            profile.id, profile.name, profile.email, profile.phoneNumber, profile.joinedAt, profile.status,
            photo = ProfilePhotoStorage.AdminUrl(profile.id, profile.ProfileImage)
        }));
    }

    // The photo that a member or an organizer uploaded.
    [HttpGet("/admin/users/photos/{id}")]
    public async Task<IActionResult> Photo(string id, CancellationToken token)
    {
        var fileName = await database.UserProfiles.Where(profile => profile.IdentityUserId == id)
            .Select(profile => profile.ProfileImage).SingleOrDefaultAsync(token);
        return ProfilePhotoStorage.ExistingPath(fileName) is { } path ? ProfilePhotoStorage.Send(this, path) : NotFound();
    }

    [HttpGet("/admin/users/accounts/{id}/status")]
    public async Task<IActionResult> ReviewStatus(string id, CancellationToken token) =>
        await accountStatus.ReviewAsync(id, token) is { } review ? Json(review) : NotFound();

    [HttpPost("/admin/users/accounts/{id}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(string id, [FromForm] bool? deactivate, CancellationToken token)
    {
        if (deactivate is null) return BadRequest();
        var error = await accountStatus.SetAsync(id, deactivate.Value, token);
        return error is null ? NoContent() : Conflict(new { message = error });
    }

    [HttpPost("/admin/users/accounts")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddUserViewModel form, CancellationToken cancellationToken)
    {
        var name = form.Name?.Trim();
        if (!ModelState.IsValid || name is null || name.Length < 2)
        {
            return BadRequest(new { message = "Enter a name and a valid email address." });
        }

        var publicUrl = configuration["Accounts:PublicBaseUrl"];
        var origin = string.IsNullOrWhiteSpace(publicUrl)
            ? $"{Request.Scheme}://{Request.Host}"
            : publicUrl.TrimEnd('/');
        var error = await accounts.CreateAndEmailAsync(name, form.Email.Trim(),
            $"{origin}/pages/login/login.html", cancellationToken);

        return error is null
            ? Ok(new { message = "The temporary password was sent by email." })
            : BadRequest(new { message = error });
    }
}
