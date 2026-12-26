using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.ViewModels.Journey;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.User)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class JourneyController(JourneyService journey, CatalogReadService catalog) : Controller
{
    // No address is written here, so the default route in Program.cs opens it: /Journey/MyJourney and /Journey/Goal/5.
    // The address /Journey alone is the public page in PublicController.
    [HttpGet]
    public async Task<IActionResult> MyJourney(CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        return View(await journey.ListAsync(memberId, token));
    }

    [HttpGet]
    public async Task<IActionResult> NewGoal(CancellationToken token) =>
        View(await catalog.GetCategoriesAsync(token));

    [HttpGet]
    public async Task<IActionResult> Goal(int id, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        var goal = await journey.ReadAsync(memberId, id, token);
        if (goal is null) Response.StatusCode = StatusCodes.Status404NotFound;
        return View(goal);
    }

    [HttpGet]
    public async Task<IActionResult> IdeaGenerator(CancellationToken token) =>
        View(await catalog.GetCategoriesAsync(token));

    [HttpPost("/journey/goals")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] CreateJourneyGoal? form, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!ModelState.IsValid || form is null) return BadRequest();
        if (JourneyService.ValidateGoal(form) is { } message) return BadRequest(new { message });
        var id = await journey.CreateAsync(memberId, form, token);
        return id is null ? BadRequest(new { message = "Choose a hobby that is still available." }) : Json(new { id });
    }

    [HttpPost("/journey/goals/{id:int}/milestones/{milestoneId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, int milestoneId, [FromBody] JourneyCompletion? form,
        CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!ModelState.IsValid || form is null) return BadRequest();
        return await journey.SetCompletedAsync(memberId, id, milestoneId, form.Done, token) ? NoContent() : NotFound();
    }

    [HttpPost("/journey/goals/{id:int}/plan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Plan(int id, [FromBody] JourneyPlanInput? form, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!ModelState.IsValid || form is null || !JourneyService.IsValidPlan(form))
            return BadRequest(new { message = "Give each remaining step a clear name of up to 250 characters." });

        var result = await journey.UpdatePlanAsync(memberId, id, form, token);
        if (result.Error is not null) return Conflict(new { message = result.Error });
        return result.Milestones is null ? NotFound() : Json(result.Milestones);
    }

    [HttpPost("/journey/goals/{id:int}/notes")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Note(int id, [FromBody] JourneyNoteInput? form, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(form?.Body) || form.Body.Trim().Length > 280)
            return BadRequest(new { message = "Write a note of up to 280 characters." });
        var note = await journey.AddNoteAsync(memberId, id, form.Body, token);
        return note is null ? NotFound() : Json(note);
    }

    [HttpPost("/journey/goals/{id:int}/session")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Session(int id, [FromBody] JourneySessionInput? form, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!ModelState.IsValid || form is null) return BadRequest();
        var result = await journey.UpdateSessionAsync(memberId, id, form, token);
        if (result.Error is not null) return Conflict(new { message = result.Error });
        return result.Session is null ? NotFound() : Json(result.Session);
    }

    private Task<int?> MemberIdAsync(CancellationToken token) =>
        journey.FindMemberAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, token);
}
