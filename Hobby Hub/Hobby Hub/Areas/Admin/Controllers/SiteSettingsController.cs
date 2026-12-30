using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Site;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("/admin/site-settings")]
public class SiteSettingsController(SiteSettingsService settings, ApplicationDbContext database) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Read(CancellationToken token) => Json(await settings.ReadAdminAsync(token));

    [HttpPost("theme")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Theme([FromBody] SiteThemeInput? input, CancellationToken token) =>
        SaveAsync(input, (form, admin) => settings.SaveThemeAsync(form, admin, token), token);

    [HttpPost("billing")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Billing([FromBody] SiteBillingInput? input, CancellationToken token) =>
        SaveAsync(input, (form, admin) => settings.SaveBillingAsync(form, admin, token), token);

    [HttpPost("contact")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Contact([FromBody] SiteContact? input, CancellationToken token) =>
        SaveAsync(input, (form, admin) => settings.SaveContactAsync(form, admin, token), token);

    [HttpPost("content/{key}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Block(string key, [FromBody] SiteBlockUpdate? input, CancellationToken token) =>
        SaveAsync(input, (form, admin) => settings.SaveBlockAsync(key, form, admin, token), token);

    [HttpDelete("content/{key}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreBlock(string key, CancellationToken token)
    {
        if (await AdminIdAsync(token) is not { } admin) return Forbid();
        await settings.RestoreBlockAsync(key, admin, token);
        return NoContent();
    }

    [HttpPost("faq")]
    [HttpPost("faq/{id}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Faq(string? id, [FromBody] SiteFaqInput? input, CancellationToken token) =>
        SaveAsync(input, (form, admin) => settings.SaveFaqAsync(id, form, admin, token), token);

    [HttpDelete("faq/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveFaq(string id, CancellationToken token)
    {
        if (await AdminIdAsync(token) is not { } admin) return Forbid();
        var error = await settings.SaveFaqAsync(id, null, admin, token);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    private async Task<IActionResult> SaveAsync<T>(T? input, Func<T, int, Task<string?>> save,
        CancellationToken token) where T : class
    {
        if (!ModelState.IsValid || input is null) return BadRequest(new { message = "Enter valid details and try again." });
        if (await AdminIdAsync(token) is not { } admin) return Forbid();
        var error = await save(input, admin);
        return error is null ? NoContent() : BadRequest(new { message = error });
    }

    private Task<int?> AdminIdAsync(CancellationToken token)
    {
        var identityId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return database.UserProfiles.Where(profile => profile.IdentityUserId == identityId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(token);
    }
}
