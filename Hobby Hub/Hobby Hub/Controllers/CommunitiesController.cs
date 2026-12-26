using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.ViewModels.Communities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CommunitiesController(CommunityService communities) : Controller
{
    // No address is written here, so the default route in Program.cs opens it: /Communities/Browse and /Communities/Feed/pottery.
    [HttpGet]
    public async Task<IActionResult> Browse(CancellationToken token) =>
        View(await communities.BrowseAsync(await MemberIdAsync(token), token));

    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    public async Task<IActionResult> Feed(string? id, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var feed = id is null ? null : await communities.ReadAsync(id, memberId, token);
        if (feed is null) Response.StatusCode = StatusCodes.Status404NotFound;
        return View(feed);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpGet("/communities/{slug}/feed")]
    public async Task<IActionResult> FeedData(string slug, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var feed = await communities.ReadAsync(slug, memberId, token);
        if (feed is null) return NotFound();
        return feed.Community.Joined ? Json(feed) : StatusCode(StatusCodes.Status403Forbidden);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/communities/{slug}/membership")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Membership(string slug, [FromBody] CommunityMembershipInput? input, CancellationToken token)
    {
        if (input is null || !ModelState.IsValid) return BadRequest();
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!await communities.SetMembershipAsync(slug, memberId, input.Joined, token)) return NotFound();

        return await communities.CardAsync(slug, memberId, token) is { } card ? Json(card) : NotFound();
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/communities/{slug}/posts")]
    [HttpPost("/communities/{slug}/posts/{postId:int}/replies")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Write(string slug, int? postId, [FromForm] string? body, IFormFile? photo,
        CancellationToken token)
    {
        body = body?.Trim();
        if (body is null or { Length: < 1 or > 500 })
            return BadRequest(new { message = "Enter a message between 1 and 500 characters." });
        var extension = photo is null ? null : await ProfilePhotoStorage.GetExtensionAsync(photo, token);
        if (photo is not null && extension is null)
            return BadRequest(new { message = "Choose a JPG or PNG image up to 2 MB." });
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();

        // The file is saved first. If the post is refused or fails, the file must not stay behind.
        var imageFile = extension is null ? null : await CommunityPhotoStorage.SaveAsync(photo!, extension, token);
        var status = 0;
        try
        {
            status = await communities.WriteAsync(slug, memberId, postId, body, imageFile, token);
        }
        finally
        {
            if (status != 204) CommunityPhotoStorage.Delete(imageFile);
        }
        return WriteResult(status);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpGet("/communities/{slug}/posts/{postId:int}/photo")]
    [HttpGet("/communities/{slug}/posts/{postId:int}/replies/{replyId:int}/photo")]
    public async Task<IActionResult> Photo(string slug, int postId, int? replyId, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var path = CommunityPhotoStorage.ExistingPath(await communities.PhotoAsync(slug, memberId, postId, replyId, token));
        if (path is null) return NotFound();
        // PictureCacheMiddleware makes the browser ask each time, so the membership is checked each time.
        return ProfilePhotoStorage.Send(this, path);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/communities/{slug}/posts/{postId:int}/reaction")]
    [HttpPost("/communities/{slug}/posts/{postId:int}/replies/{replyId:int}/reaction")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> React(string slug, int postId, int? replyId, [FromBody] CommunityReactionInput? input,
        CancellationToken token)
    {
        if (input is null || input.Kind is not null && !ReactionKinds.All.Contains(input.Kind)) return BadRequest();
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var status = replyId is { } id
            ? await communities.ReactToReplyAsync(slug, memberId, postId, id, input.Kind, token)
            : await communities.ReactToPostAsync(slug, memberId, postId, input.Kind, token);
        return WriteResult(status);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/communities/{slug}/posts/{postId:int}/remove")]
    [HttpPost("/communities/{slug}/posts/{postId:int}/replies/{replyId:int}/remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(string slug, int postId, int? replyId, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        return WriteResult(await communities.RemoveAsync(slug, memberId, postId, replyId, token));
    }

    private Task<int?> MemberIdAsync(CancellationToken token) =>
        communities.MemberIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier), token);

    private IActionResult WriteResult(int status) => status switch
    {
        204 => NoContent(),
        403 => StatusCode(403, new { message = "Join this community to participate." }),
        _ => NotFound(new { message = "This community or post is unavailable." })
    };
}
