using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.ViewModels.Communities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CommunityModerationController(ApplicationDbContext database, CommunityService communities) : Controller
{
    [HttpGet("/admin/community-records")]
    public async Task<IActionResult> List(CancellationToken token) => Json(await database.Communities.AsNoTracking()
        .OrderBy(item => item.Name)
        .Select(item => new
        {
            id = item.CommunityId, item.Name, slug = item.Hobby.Slug, hobby = item.Hobby.Name, category = item.Hobby.Category.Name, item.Status, item.Description,
            members = database.CommunityMemberships.Count(row => row.CommunityId == item.CommunityId),
            posts = database.CommunityPosts.Count(row => row.CommunityId == item.CommunityId && row.Status != "Removed")
        }).ToListAsync(token));

    [HttpGet("/admin/community-records/{id:int}/posts")]
    public async Task<IActionResult> Posts(int id, CancellationToken token) =>
        Json(await communities.ModerationAsync(id, token));

    [HttpGet("/admin/community-posts/{id:int}/photo")]
    [HttpGet("/admin/community-replies/{id:int}/photo")]
    public async Task<IActionResult> Photo(int id, CancellationToken token)
    {
        var imageFile = Request.Path.StartsWithSegments("/admin/community-replies")
            ? await database.CommunityPostReplies.Where(item => item.ReplyId == id).Select(item => item.ImageFile).SingleOrDefaultAsync(token)
            : await database.CommunityPosts.Where(item => item.PostId == id).Select(item => item.ImageFile).SingleOrDefaultAsync(token);
        var path = CommunityPhotoStorage.ExistingPath(imageFile);
        return path is null ? NotFound() : ProfilePhotoStorage.Send(this, path);
    }

    [HttpPost("/admin/community-records/{id:int}/details")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [FromBody] CommunityDetailsInput? input, CancellationToken token)
    {
        var name = input?.Name?.Trim();
        var description = input?.Description?.Trim() ?? "";
        if (name is null or { Length: < 1 or > 150 } || description.Length > 2000)
            return BadRequest(new { message = "Write a group name of up to 150 characters and a description of up to 2000." });

        var count = await database.Communities.Where(item => item.CommunityId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Name, name)
                .SetProperty(item => item.Description, description), token);
        return count == 0 ? NotFound() : NoContent();
    }
    [HttpPost("/admin/community-records/{id:int}/status")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Status(int id, [FromBody] CommunityVisibilityInput? input, CancellationToken token)
    {
        if (input is null || !ModelState.IsValid) return BadRequest();
        var status = input.Visible ? "Active" : "Archived";
        var count = await database.Communities.Where(item => item.CommunityId == id)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token);
        return count == 0 ? NotFound() : NoContent();
    }

    [HttpPost("/admin/community-posts/{id:int}/visibility")]
    [HttpPost("/admin/community-replies/{id:int}/visibility")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Visibility(int id, [FromBody] CommunityVisibilityInput? input, CancellationToken token)
    {
        if (input is null || !ModelState.IsValid) return BadRequest();
        var status = input.Visible ? "Visible" : "Hidden";
        // What a member deleted stays deleted.
        var count = Request.Path.StartsWithSegments("/admin/community-replies")
            ? await database.CommunityPostReplies.Where(item => item.ReplyId == id && item.Status != "Removed")
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token)
            : await database.CommunityPosts.Where(item => item.PostId == id && item.Status != "Removed")
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status), token);
        return count == 0 ? NotFound() : NoContent();
    }
}
