using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Security.Claims;
using System.Text.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Discovery;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Caching.Memory;

namespace Hobby_Hub.Controllers;

public class DiscoveryController(CatalogReadService catalog, DiscoveryQuestionReadService questions,
    DiscoveryAiService analyst, IMemoryCache results, DiscoverySavedHobbies savedHobbies,
    PublishedActivityReadService activities) : Controller
{
    private static readonly ConcurrentDictionary<string, byte> ActiveAnalyses = new();
    // The same time as the session in Program.cs, so the answers and their suggestions stay together.
    private static readonly TimeSpan KeepResults = TimeSpan.FromHours(12);

    // No address is written here, so the default route in Program.cs opens it: /Discovery/Flow and /Discovery/Quiz.
    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    public IActionResult Flow()
    {
        // A member who already has suggestions sees them again instead of the introduction.
        var hasResults = HttpContext.Session.GetString(AttemptKey) is not null && results.TryGetValue(ResultKey, out _);
        return hasResults ? RedirectToAction(nameof(Quiz)) : View();
    }

    [Authorize(Roles = AccountRoles.User)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet]
    public async Task<IActionResult> Quiz(CancellationToken cancellationToken)
    {
        var hobbies = await catalog.GetDiscoveryHobbiesAsync(cancellationToken);
        var questionBank = await questions.GetActiveQuestionsAsync(cancellationToken);
        var bankVersion = BankVersion(questionBank);
        var savedAttempt = HttpContext.Session.GetString(AttemptKey);
        var attempt = savedAttempt is null ? null : JsonSerializer.Deserialize<DiscoveryAttemptViewModel>(savedAttempt);
        if (attempt is not null && (attempt.BankVersion != bankVersion || !DiscoveryAnswerValidator.IsValid(attempt, questionBank)))
        {
            HttpContext.Session.Remove(AttemptKey);
            attempt = null;
        }

        var savedHobbyIds = await savedHobbies.GetSavedSlugsAsync(AccountId, cancellationToken);
        // The results page shows what is open now for the chosen hobby.
        var published = await activities.GetBrowseAsync(true, cancellationToken);
        var open = published.Where(activity => activity.Seats > 0).OrderBy(activity => activity.NextStartsAt).ToList();
        return View(new DiscoveryQuizViewModel(hobbies, questionBank, attempt, savedHobbyIds, bankVersion, open));
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/pages/hobbyDiscovery/discoveryFlow/quiz/answers")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(32768)]
    public async Task<IActionResult> SaveAnswers([FromBody] DiscoveryAttemptViewModel? attempt,
        CancellationToken cancellationToken)
    {
        var bank = await questions.GetActiveQuestionsAsync(cancellationToken);
        if (attempt is not null && attempt.BankVersion != BankVersion(bank))
            return Conflict(new { message = "The quiz questions were updated. Refresh to start the updated quiz." });

        if (!ModelState.IsValid || attempt is null || !DiscoveryAnswerValidator.IsValid(attempt, bank))
        {
            return BadRequest();
        }

        HttpContext.Session.SetString(AttemptKey, JsonSerializer.Serialize(attempt));
        return NoContent();
    }

    [Authorize(Roles = AccountRoles.User)]
    [ValidateAntiForgeryToken]
    [HttpPost("/pages/hobbyDiscovery/discoveryFlow/quiz/analyze")]
    public async Task<IActionResult> Analyze([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AnalyzeRequest? request, CancellationToken cancellationToken)
    {
        var saved = HttpContext.Session.GetString(AttemptKey);
        var attempt = saved is null ? null : JsonSerializer.Deserialize<DiscoveryAttemptViewModel>(saved);
        var questionBank = await questions.GetActiveQuestionsAsync(cancellationToken);
        if (attempt is not null && attempt.BankVersion != BankVersion(questionBank))
            return Conflict(new { message = "The quiz questions were updated. Refresh to start the updated quiz." });

        if (!ModelState.IsValid || attempt is null || questionBank.Count == 0 ||
            !DiscoveryAnswerValidator.IsValid(attempt, questionBank) ||
            questionBank.Any(question => question.Required && !attempt.Answers.ContainsKey(question.Id)))
        {
            return BadRequest(new { message = "Answer the required questions before requesting suggestions." });
        }

        var answers = DiscoveryAnswerReader.Read(attempt, questionBank);
        var hobbies = await catalog.GetDiscoveryHobbiesAsync(cancellationToken);
        var input = JsonSerializer.Serialize(new { answers, hobbies });
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
        var arabic = request?.Language == "ar";
        // A double click or another tab should not trigger a second provider request.
        if (!ActiveAnalyses.TryAdd(AttemptKey, 0))
            return Conflict(new { message = "Discovery is already analyzing your answers. Please try again shortly." });

        try
        {
            results.TryGetValue(FollowUpKey, out FollowUpProgress? progress);
            if (progress?.Fingerprint != fingerprint)
                progress = new FollowUpProgress(fingerprint, [], progress?.RequestsUsed ?? 0, false);

            if (request?.FollowUpId is not null && !ApplyFollowUpAnswer(progress.Items, request))
                return BadRequest(new { message = "This question has changed. Please try again." });

            if (results.TryGetValue(ResultKey, out CachedAnalysis? cached) && cached?.Fingerprint == fingerprint)
                return Ok(await InLanguageAsync(cached, arabic, cancellationToken));

            AddFollowUpAnswers(answers, progress.Items);
            var pending = progress.Items.LastOrDefault(item => item.Answer is null);
            var lastAnswer = progress.Items.LastOrDefault()?.Answer;
            if (pending is null && !progress.Stopped && progress.RequestsUsed < 2 &&
                (progress.Items.Count == 0 ? ShouldAskFollowUp(answers) : lastAnswer?.Contains(NotSure) == false))
            {
                var question = await analyst.AskFollowUpAsync(answers, cancellationToken);
                progress = progress with { RequestsUsed = progress.RequestsUsed + 1, Stopped = question?.English is null || IsRepeated(question, progress.Items) };
                if (question is not null && !progress.Stopped)
                {
                    pending = new FollowUpItem(Guid.NewGuid(), question, null);
                    progress.Items.Add(pending);
                }
            }

            results.Set(FollowUpKey, progress, KeepResults);
            if (pending is not null)
                return Ok(new { followUp = new { pending.Id, Number = progress.Items.Count, pending.Question.English, pending.Question.Arabic } });

            var result = await analyst.AnalyzeAsync(answers, hobbies, arabic, cancellationToken);
            if (result is null)
                return StatusCode(503, new { message = "Suggestions are temporarily unavailable. Your answers are still here." });

            results.Remove(TranslationKey);
            results.Set(ResultKey, new CachedAnalysis(fingerprint, arabic, result), KeepResults);
            return Ok(result);
        }
        finally
        {
            ActiveAnalyses.TryRemove(AttemptKey, out _);
        }
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/pages/hobbyDiscovery/discoveryFlow/quiz/restart")]
    [ValidateAntiForgeryToken]
    public IActionResult Restart()
    {
        HttpContext.Session.Remove(AttemptKey);
        results.Remove(ResultKey);
        results.Remove(TranslationKey);
        results.Remove(FollowUpKey);
        return NoContent();
    }

    [Authorize(Roles = AccountRoles.User)]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    [HttpPost("/pages/hobbyDiscovery/discoveryFlow/quiz/saved-hobby")]
    public async Task<IActionResult> SaveHobby([FromBody] SaveHobbyRequest? request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || request is null || string.IsNullOrWhiteSpace(request.HobbyId) ||
            request.HobbyId.Length > 80) return BadRequest();

        var updated = await savedHobbies.SetSavedAsync(AccountId, request.HobbyId, request.Saved, cancellationToken);
        return updated ? NoContent() : NotFound(new { message = "This hobby is no longer available to save." });
    }

    private async Task<DiscoveryAiResult> InLanguageAsync(CachedAnalysis cached, bool arabic, CancellationToken cancellationToken)
    {
        if (cached.Arabic == arabic) return cached.Result;
        if (results.TryGetValue(TranslationKey, out CachedAnalysis? saved) && saved?.Fingerprint == cached.Fingerprint)
            return saved.Result;

        // Without a translation the member still sees the suggestions, in the first language.
        var translated = await analyst.TranslateAsync(cached.Result, arabic, cancellationToken);
        if (translated is null) return cached.Result;
        results.Set(TranslationKey, cached with { Arabic = arabic, Result = translated }, KeepResults);
        return translated;
    }

    // The analyst sometimes asks the first question again with other words. The options show it.
    private static bool IsRepeated(DiscoveryFollowUp question, List<FollowUpItem> items) =>
        items.Any(item => item.Question.English!.Prompt == question.English!.Prompt ||
            item.Question.English.Options.Intersect(question.English.Options, StringComparer.OrdinalIgnoreCase).Any());

    private static bool ApplyFollowUpAnswer(List<FollowUpItem> items, AnalyzeRequest submission)
    {
        var index = items.FindIndex(item => item.Id == submission.FollowUpId);
        if (index < 0) return false;

        var item = items[index];
        var chosen = submission.Options?.Distinct().Order().ToArray() ?? [];
        if (chosen.Length == 0 || chosen[0] < NotSure || chosen[^1] >= item.Question.English!.Options.Count) return false;
        if (chosen.Contains(NotSure) && chosen.Length > 1) return false;
        if (item.Answer is not null) return item.Answer.SequenceEqual(chosen);

        items[index] = item with { Answer = chosen };
        return true;
    }

    private static string BankVersion(List<DiscoveryQuestionViewModel> bank) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(bank)));

    private static void AddFollowUpAnswers(List<DiscoveryAiAnswer> answers, List<FollowUpItem> items)
    {
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item.Answer is null || item.Question.English is not { } question) continue;
            var choices = item.Answer.Select(answer => answer == NotSure
                ? new DiscoveryAiChoice(answer.ToString(), "Not sure yet", "Unknown", [])
                : new DiscoveryAiChoice(answer.ToString(), question.Options[answer], "Preference", [])).ToList();
            answers.Add(new DiscoveryAiAnswer($"follow-up-{index + 1}", question.Prompt, choices));
        }
    }

    private static bool ShouldAskFollowUp(List<DiscoveryAiAnswer> answers)
    {
        var interests = answers.SelectMany(answer => answer.Choices).Where(choice => choice.Meaning == "Positive")
            .SelectMany(choice => choice.HobbyIds).Distinct().Count();
        var cannotSpend = answers.Any(answer => answer.QuestionId == "C03" && answer.Choices.Any(choice => choice.Id == "zero"));
        var hasUncertainAnswers = answers.Any(answer => answer.QuestionId.StartsWith("I", StringComparison.Ordinal) &&
            answer.Choices.Any(choice => choice.Meaning == "Unknown"));
        // With more than three interests, one more answer decides which three to show.
        return (interests == 0 && hasUncertainAnswers) || (interests > 1 && cannotSpend) || interests > 3;
    }

    public record AnalyzeRequest(string? Language, Guid? FollowUpId, int[]? Options);
    public record SaveHobbyRequest(string HobbyId, bool Saved);
    private record FollowUpItem(Guid Id, DiscoveryFollowUp Question, int[]? Answer);
    private record FollowUpProgress(string Fingerprint, List<FollowUpItem> Items, int RequestsUsed, bool Stopped);

    private record CachedAnalysis(string Fingerprint, bool Arabic, DiscoveryAiResult Result);

    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string AttemptKey => $"Discovery:{AccountId}";
    private string ResultKey => $"{AttemptKey}:{HttpContext.Session.Id}";
    private string TranslationKey => ResultKey + ":translation";
    private string FollowUpKey => ResultKey + ":follow-up";
    private const int NotSure = -1;
}
