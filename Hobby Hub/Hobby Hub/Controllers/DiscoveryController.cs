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
    DiscoveryAiService analyst, IMemoryCache results, DiscoverySavedHobbies savedHobbies) : Controller
{
    private static readonly ConcurrentDictionary<string, byte> ActiveAnalyses = new();

    // No address is written here, so the default route in Program.cs opens it: /Discovery/Flow and /Discovery/Quiz.
    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    public IActionResult Flow() => View();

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
        return View(new DiscoveryQuizViewModel(hobbies, questionBank, attempt, savedHobbyIds, bankVersion));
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
    public async Task<IActionResult> Analyze([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FollowUpSubmission? submission, CancellationToken cancellationToken)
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
        var sessionKey = $"{AttemptKey}:{HttpContext.Session.Id}";
        // A double click or another tab should not trigger a second provider request.
        if (!ActiveAnalyses.TryAdd(AttemptKey, 0))
            return Conflict(new { message = "Discovery is already analyzing your answers. Please try again shortly." });

        try
        {
            var followUpKey = sessionKey + ":follow-up";
            results.TryGetValue(followUpKey, out FollowUpProgress? progress);
            if (progress?.Fingerprint != fingerprint)
                progress = new FollowUpProgress(fingerprint, [], progress?.RequestsUsed ?? 0, false);

            if (submission is not null && !ApplyFollowUpAnswer(progress.Items, submission))
                return BadRequest(new { message = "This question has changed. Please try again." });

            if (results.TryGetValue(sessionKey, out CachedAnalysis? cached) && cached?.Fingerprint == fingerprint)
                return Ok(cached.Result);

            AddFollowUpAnswers(answers, progress.Items);
            var pending = progress.Items.LastOrDefault(item => item.Answer is null);
            var lastAnswer = progress.Items.LastOrDefault()?.Answer;
            if (pending is null && !progress.Stopped && progress.RequestsUsed < 2 &&
                (progress.Items.Count == 0 ? ShouldAskFollowUp(answers) : lastAnswer >= 0))
            {
                var question = await analyst.AskFollowUpAsync(answers, cancellationToken);
                progress = progress with { RequestsUsed = progress.RequestsUsed + 1, Stopped = question?.Prompt is null };
                if (question?.Prompt is not null)
                {
                    pending = new FollowUpItem(Guid.NewGuid(), question, null);
                    progress.Items.Add(pending);
                }
            }

            results.Set(followUpKey, progress, TimeSpan.FromMinutes(20));
            if (pending is not null)
                return Ok(new { followUp = new { pending.Id, pending.Question.Prompt, pending.Question.Options } });

            var result = await analyst.AnalyzeAsync(answers, hobbies, cancellationToken);
            if (result is null)
                return StatusCode(503, new { message = "Suggestions are temporarily unavailable. Your answers are still here." });

            results.Set(sessionKey, new CachedAnalysis(fingerprint, result), TimeSpan.FromMinutes(20));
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
        var sessionKey = $"{AttemptKey}:{HttpContext.Session.Id}";
        results.Remove(sessionKey);
        results.Remove(sessionKey + ":follow-up");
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

    private static bool ApplyFollowUpAnswer(List<FollowUpItem> items, FollowUpSubmission submission)
    {
        var index = items.FindIndex(item => item.Id == submission.Id);
        if (index < 0) return false;

        var item = items[index];
        if (submission.Option < -1 || submission.Option >= item.Question.Options.Count) return false;
        if (item.Answer.HasValue) return item.Answer.Value == submission.Option;

        items[index] = item with { Answer = submission.Option };
        return true;
    }

    private static string BankVersion(List<DiscoveryQuestionViewModel> bank) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(bank)));

    private static void AddFollowUpAnswers(List<DiscoveryAiAnswer> answers, List<FollowUpItem> items)
    {
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item.Answer is not int answer || item.Question.Prompt is not string prompt) continue;
            answers.Add(new DiscoveryAiAnswer($"follow-up-{index + 1}", prompt,
                [new(answer.ToString(), answer < 0 ? "Not sure yet" : item.Question.Options[answer],
                    answer < 0 ? "Unknown" : "Preference", [])]));
        }
    }

    private static bool ShouldAskFollowUp(List<DiscoveryAiAnswer> answers)
    {
        var interests = answers.SelectMany(answer => answer.Choices).Where(choice => choice.Meaning == "Positive")
            .SelectMany(choice => choice.HobbyIds).Distinct().Count();
        var cannotSpend = answers.Any(answer => answer.QuestionId == "C03" && answer.Choices.Any(choice => choice.Id == "zero"));
        var hasUncertainAnswers = answers.Any(answer => answer.QuestionId.StartsWith("I", StringComparison.Ordinal) &&
            answer.Choices.Any(choice => choice.Meaning == "Unknown"));
        return (interests == 0 && hasUncertainAnswers) || (interests > 1 && cannotSpend);
    }

    public record FollowUpSubmission(Guid Id, int Option);
    public record SaveHobbyRequest(string HobbyId, bool Saved);
    private record FollowUpItem(Guid Id, DiscoveryFollowUp Question, int? Answer);
    private record FollowUpProgress(string Fingerprint, List<FollowUpItem> Items, int RequestsUsed, bool Stopped);

    private record CachedAnalysis(string Fingerprint, DiscoveryAiResult Result);

    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private string AttemptKey => $"Discovery:{AccountId}";
}
