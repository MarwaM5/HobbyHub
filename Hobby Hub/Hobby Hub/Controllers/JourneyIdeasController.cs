using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.ViewModels.Journey;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.User)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("/journey/ideas")]
public class JourneyIdeasController(JourneyService journey, CatalogReadService catalog, JourneyAiService ai,
    IMemoryCache drafts) : Controller
{
    [HttpPost("generate")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("JourneyAi")]
    public Task<IActionResult> Generate([FromBody] JourneyIdeaInput? form, CancellationToken token) =>
        RequestIdeaAsync(form, titleOnly: false, token);

    [HttpPost("suggest-title")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("JourneyAi")]
    public Task<IActionResult> SuggestTitle([FromBody] JourneyIdeaInput? form, CancellationToken token) =>
        RequestIdeaAsync(form, titleOnly: true, token);

    [HttpPost("save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([FromBody] JourneyIdeaSave? form, CancellationToken token)
    {
        if (!ModelState.IsValid || form is null) return BadRequest();
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!drafts.TryGetValue<IdeaDraft>(DraftKey(memberId, form.IdeaId), out var draft) || draft is null)
            return NotFound(new { message = "This idea expired. Generate another idea to save it." });

        // Each preview has one save gate, even when two requests arrive together.
        await draft.SaveGate.WaitAsync(token);
        try
        {
            if (draft.SavedGoalId is { } existing) return Json(new { id = existing });
            var goal = new CreateJourneyGoal(draft.HobbyId, draft.Idea.Title, draft.PlannedMinutes,
                draft.Idea.Steps!.Select(step => (string?)step.Title!.Trim()).ToList());
            var details = draft.Idea.Steps!.Select(step => (string?)step.Instruction!.Trim()).ToList();
            var id = await journey.CreateAsync(memberId, goal, token, "Generator", draft.Idea.Description!.Trim(), details);
            if (id is null) return Conflict(new { message = "This hobby is no longer available for new goals." });
            draft.SavedGoalId = id;
            return Json(new { id });
        }
        finally
        {
            draft.SaveGate.Release();
        }
    }

    private async Task<IActionResult> RequestIdeaAsync(JourneyIdeaInput? form, bool titleOnly, CancellationToken token)
    {
        if (!ModelState.IsValid || form is null || string.IsNullOrWhiteSpace(form.HobbyId) ||
            (!titleOnly && (form.Level is not ("Beginner" or "Some experience" or "Confident") ||
                !PracticeSessionTiming.ValidDuration(form.PlannedMinutes) || form.Tools?.Length > 250)))
            return BadRequest(new { message = "Choose a hobby and valid session preferences." });
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();

        var hobby = (await catalog.GetDiscoveryHobbiesAsync(token)).FirstOrDefault(item => item.Id == form.HobbyId);
        if (hobby is null) return BadRequest(new { message = "Choose a hobby that is still available." });
        string? previousTitle = null;
        if (form.PreviousIdea is { } previous &&
            drafts.TryGetValue<IdeaDraft>(DraftKey(memberId, previous), out var previousDraft) &&
            previousDraft?.HobbyId == hobby.Id)
            previousTitle = previousDraft.Idea.Title;

        var idea = await ai.GenerateAsync(hobby, form, previousTitle, titleOnly, token);
        if (idea is null)
            return StatusCode(503, new { message = "Ideas are temporarily unavailable. Please try again shortly." });
        if (titleOnly) return Json(new { title = idea.Title });

        var id = Guid.NewGuid();
        drafts.Set(DraftKey(memberId, id), new IdeaDraft(hobby.Id, form.PlannedMinutes, idea), TimeSpan.FromMinutes(30));
        return Json(new { ideaId = id, idea, hobbyName = hobby.Name, emoji = hobby.Emoji });
    }

    private Task<int?> MemberIdAsync(CancellationToken token) =>
        journey.FindMemberAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, token);

    private static string DraftKey(int memberId, Guid id) => $"journey-idea:{memberId}:{id}";

    private sealed record IdeaDraft(string HobbyId, int PlannedMinutes, JourneyIdea Idea)
    {
        public SemaphoreSlim SaveGate { get; } = new(1, 1);
        public int? SavedGoalId { get; set; }
    }
}
