using System.Collections.Concurrent;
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
    // The same time as the quiz suggestions. An idea costs an AI request, so it stays until it is saved or replaced.
    private static readonly TimeSpan KeepIdeas = TimeSpan.FromHours(12);
    private static readonly ConcurrentDictionary<int, byte> ActiveRequests = new();

    // The generator page asks for this when it opens, so a reload or another page never loses the idea. It uses no AI.
    [HttpGet("current")]
    public async Task<IActionResult> Current(string? language, CancellationToken token)
    {
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        // Read this first: when the request has just ended, its idea is already kept.
        var working = ActiveRequests.ContainsKey(memberId);
        var draft = drafts.Get<IdeaDraft>(LatestKey(memberId));
        return Json(new { working, latest = draft is null ? null : ForPage(draft, language == "ar") });
    }

    [HttpPost("translate")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("JourneyAi")]
    public async Task<IActionResult> Translate([FromBody] JourneyIdeaTranslation? form, CancellationToken token)
    {
        if (!ModelState.IsValid || form is null) return BadRequest();
        if (await MemberIdAsync(token) is not { } memberId) return Forbid();
        if (!drafts.TryGetValue<IdeaDraft>(DraftKey(memberId, form.IdeaId), out var draft) || draft is null)
            return NotFound(new { message = "This idea expired. Generate another idea to save it." });

        var arabic = form.Language == "ar";
        // Each idea is translated once. A second request waits here and then finds the translation.
        await draft.Gate.WaitAsync(token);
        try
        {
            if (arabic != draft.Arabic)
                draft.Translation ??= await ai.TranslateAsync(draft.Idea, draft.PlannedMinutes, arabic, CancellationToken.None);
            if (arabic != draft.Arabic && draft.Translation is null)
                return StatusCode(503, new { message = "We could not translate your idea now. It is still here in its first language." });
            return Json(ForPage(draft, arabic));
        }
        finally
        {
            draft.Gate.Release();
        }
    }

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
        await draft.Gate.WaitAsync(token);
        try
        {
            if (draft.SavedGoalId is { } existing) return Json(new { id = existing });
            // Save the language the member is reading.
            var idea = draft.In(form.Language == "ar");
            var goal = new CreateJourneyGoal(draft.HobbyId, idea.Title, draft.PlannedMinutes,
                idea.Steps!.Select(step => (string?)step.Title!.Trim()).ToList());
            var details = idea.Steps!.Select(step => (string?)step.Instruction!.Trim()).ToList();
            var id = await journey.CreateAsync(memberId, goal, token, "Generator", idea.Description!.Trim(), details);
            if (id is null) return Conflict(new { message = "This hobby is no longer available for new goals." });
            draft.SavedGoalId = id;
            // The idea is in My Journey now, so the generator opens empty next time.
            if (drafts.Get<IdeaDraft>(LatestKey(memberId)) == draft) drafts.Remove(LatestKey(memberId));
            return Json(new { id });
        }
        finally
        {
            draft.Gate.Release();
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
            previousTitle = previousDraft.In(form.Language == "ar").Title;

        const string unavailable = "Ideas are temporarily unavailable. Please try again shortly.";
        if (titleOnly)
        {
            var suggestion = await ai.GenerateAsync(hobby, form, previousTitle, titleOnly, token);
            return suggestion is null ? StatusCode(503, new { message = unavailable }) : Json(new { title = suggestion.Title });
        }

        // A reload or another tab must not pay for a second idea while the first one is on its way.
        if (!ActiveRequests.TryAdd(memberId, 0))
            return Conflict(new { message = "Your idea is already on its way. Please wait a moment." });
        try
        {
            // No request token here: when the member leaves the page, the idea is still finished and kept.
            var idea = await ai.GenerateAsync(hobby, form, previousTitle, titleOnly, CancellationToken.None);
            if (idea is null) return StatusCode(503, new { message = unavailable });

            var tools = form.Tools?.Trim() ?? "";
            var draft = new IdeaDraft(Guid.NewGuid(), hobby.Id, hobby.Name, form.Level!, form.PlannedMinutes,
                tools, form.Language == "ar", idea with { Tools = tools });
            drafts.Set(DraftKey(memberId, draft.Id), draft, KeepIdeas);
            drafts.Set(LatestKey(memberId), draft, KeepIdeas);
            return Json(ForPage(draft, draft.Arabic));
        }
        finally
        {
            ActiveRequests.TryRemove(memberId, out _);
        }
    }

    // What the page needs to show the idea and the choices behind it.
    // Before the first translation it gives the idea in its first language, and "language" says which one that is.
    private static object ForPage(IdeaDraft draft, bool arabic) => new
    {
        ideaId = draft.Id, language = (draft.Translation is null ? draft.Arabic : arabic) ? "ar" : "en", idea = draft.In(arabic),
        draft.HobbyId, draft.HobbyName, draft.Level, draft.PlannedMinutes, draft.Tools
    };

    private Task<int?> MemberIdAsync(CancellationToken token) =>
        journey.FindMemberAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, token);

    private static string DraftKey(int memberId, Guid id) => $"journey-idea:{memberId}:{id}";
    private static string LatestKey(int memberId) => $"journey-idea:{memberId}:latest";

    // Idea is the text the AI wrote first. Translation is the same idea in the other language.
    private sealed class IdeaDraft(Guid id, string hobbyId, string hobbyName, string level, int plannedMinutes,
        string tools, bool arabic, JourneyIdea idea)
    {
        public Guid Id { get; } = id;
        public string HobbyId { get; } = hobbyId;
        public string HobbyName { get; } = hobbyName;
        public string Level { get; } = level;
        public int PlannedMinutes { get; } = plannedMinutes;
        public string Tools { get; } = tools;
        public bool Arabic { get; } = arabic;
        public JourneyIdea Idea { get; } = idea;
        public JourneyIdea? Translation { get; set; }
        public JourneyIdea In(bool wanted) => wanted == Arabic ? Idea : Translation ?? Idea;
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public int? SavedGoalId { get; set; }
    }
}
