using System.Security.Claims;
using Hobby_Hub.Models;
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
    public async Task<IActionResult> Write(string slug, int? postId, [FromBody] CommunityTextInput? input,
        CancellationToken token)
    {
        var body = input?.Body?.Trim();
        if (body is null or { Length: < 1 or > 500 })
            return BadRequest(new { message = "Enter a message between 1 and 500 characters." });
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        return WriteResult(await communities.WriteAsync(slug, memberId, postId, body, token));
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/communities/{slug}/posts/{postId:int}/helpful")]
    [ValidateAntiForgeryToken]
    [HttpPost("/communities/{slug}/posts/{postId:int}/replies/{replyId:int}/helpful")]
    public async Task<IActionResult> Helpful(string slug, int postId, int? replyId, [FromBody] CommunityHelpfulInput? input,
        CancellationToken token)
    {
        if (input is null || !ModelState.IsValid) return BadRequest();
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var status = replyId is { } id
            ? await communities.SetReplyHelpfulAsync(slug, memberId, postId, id, input.Helpful, token)
            : await communities.SetHelpfulAsync(slug, memberId, postId, input.Helpful, token);
        return WriteResult(status);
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
