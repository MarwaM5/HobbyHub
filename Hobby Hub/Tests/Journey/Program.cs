using System.Net;
using System.Net.Http.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Journey;
using Hobby_Hub.ViewModels.Catalog;
using Hobby_Hub.ViewModels.Journey;
using Microsoft.Extensions.Options;

var goal = new CreateJourneyGoal("photography", "Photograph one subject", 20, ["Take a photo"]);
Require(JourneyService.ValidateGoal(goal) is null, "Valid manual goal");
Require(JourneyService.ValidateGoal(goal with { PlannedMinutes = 481 }) is not null, "Reject an oversized session");
Require(JourneyService.ValidateGoal(goal with { Milestones = [" "] }) is not null, "Reject blank milestones");
Require(JourneyService.ValidateGoal(goal with { HobbyId = null }) is not null, "Require a hobby");

Require(JourneyService.IsValidPlan(new(2, [new(5, "Rename this step"), new(null, "Add a new step"), new(null, "Practice again")])),
    "Accept edits and several new milestones together");
Require(JourneyService.IsValidPlan(new(0, [new(null, "Add a first step")])),
    "Accept a new step for a goal without milestones");
Require(!JourneyService.IsValidPlan(new(2, [new(5, "First edit"), new(5, "Second edit")])),
    "Reject duplicate existing milestone edits");
Require(!JourneyService.IsValidPlan(new(1, [new(null, " ")])),
    "Reject a blank new milestone");

var start = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);
var session = new PracticeSession { SessionId = 1, PlannedMinutes = 5, Status = "Running", LastResumedAt = start };
Require(PracticeSessionTiming.Apply(session, "pause", 0, start.AddSeconds(20)) is null &&
    session.PracticedSeconds == 20, "Pause records practice");
Require(PracticeSessionTiming.Snapshot(session, start.AddMinutes(4)).ElapsedSeconds == 20, "Paused time is excluded");
Require(PracticeSessionTiming.Apply(session, "resume", 0, start.AddMinutes(4)) is null, "Resume paused session");
Require(PracticeSessionTiming.Snapshot(session, start.AddMinutes(10)) is { Status: "Expired", ElapsedSeconds: 300 },
    "Expiry caps elapsed time");
Require(PracticeSessionTiming.Apply(session, "extend", 5, start.AddMinutes(10)) is null &&
    session is { Status: "Running", PlannedMinutes: 10 }, "Extend an expired session");
Require(PracticeSessionTiming.Apply(session, "end", 0, start.AddMinutes(10).AddSeconds(25)) is null &&
    session is { Status: "Ended", PracticedSeconds: 325 }, "End preserves practice without counting expired time");
Require(PracticeSessionTiming.Apply(session, "resume", 0, start.AddMinutes(12)) is not null, "Cannot resume ended sessions");
Console.WriteLine("PASS: manual goal validation and pause/resume, expiry, extension and end timing.");

var options = new JourneyAiOptions();
options.Primary.Endpoint = "https://primary.example.test/chat/completions";
options.Primary.ApiKey = "test-primary";
options.Primary.Model = "test";
options.Backup.Endpoint = "https://backup.example.test/chat/completions";
options.Backup.ApiKey = "test-backup";
options.Backup.Model = "test";
var hobby = new DiscoveryHobbyViewModel("photography", "Photography", "creative", null, "Photography", "Choose a subject.", "Camera", "Creative");
var input = new JourneyIdeaInput("photography", "Beginner", 15, "Phone", null);
var validResponse = """{"title":"Frame one object","description":"Take two photographs.","place":"Near a window","steps":[{"title":"Frame the object","instruction":"Take a wide photo.","minutes":4},{"title":"Move closer","instruction":"Take a close photo.","minutes":5}]}""";

using var primary = new Replies(validResponse);
using var primaryClient = new HttpClient(primary);
var service = new JourneyAiService(primaryClient, Options.Create(options));
Require(await service.GenerateAsync(hobby, input, null, false, default) is not null && primary.Hosts.Count == 1,
    "Valid primary output needs no backup");

using var fallback = new Replies(validResponse.Replace("\"minutes\":4", "\"minutes\":45"), validResponse);
using var fallbackClient = new HttpClient(fallback);
service = new JourneyAiService(fallbackClient, Options.Create(options));
Require(await service.GenerateAsync(hobby, input, null, false, default) is not null &&
    fallback.Hosts.SequenceEqual(["primary.example.test", "backup.example.test"]),
    "Invalid primary output triggers one independent backup request");

using var unavailable = new Replies(null, null);
using var unavailableClient = new HttpClient(unavailable);
service = new JourneyAiService(unavailableClient, Options.Create(options));
Require(await service.GenerateAsync(hobby, input, null, false, default) is null && unavailable.Hosts.Count == 2,
    "Dual provider failure returns no suggestion");
Console.WriteLine("PASS: Journey AI primary, validated fallback, duration budget, and dual failure.");

var arabicResponse = """{"title":"صوّر شيئًا واحدًا","description":"التقط صورتين.","place":"قرب نافذة","steps":[{"title":"ضع الشيء في الإطار","instruction":"التقط صورة واسعة.","minutes":4},{"title":"اقترب","instruction":"التقط صورة قريبة.","minutes":5}]}""";
using var arabicPage = new Replies(validResponse, arabicResponse);
using var arabicClient = new HttpClient(arabicPage);
service = new JourneyAiService(arabicClient, Options.Create(options));
var arabicIdea = await service.GenerateAsync(hobby, input with { Language = "ar" }, null, false, default);
Require(arabicIdea?.Title == "صوّر شيئًا واحدًا" && arabicPage.Hosts.Count == 2,
    "An English answer is not accepted on the Arabic page");

using var translation = new Replies(arabicResponse.Replace("\"minutes\":4", "\"minutes\":3"), validResponse);
using var translationClient = new HttpClient(translation);
service = new JourneyAiService(translationClient, Options.Create(options));
var translated = await service.TranslateAsync(arabicIdea!, 15, arabic: false, default);
Require(translated?.Title == "Frame one object" && translation.Hosts.Count == 2,
    "A translation keeps the minutes of every step and uses the wanted language");
Console.WriteLine("PASS: Journey ideas follow the page language and translations keep the same steps.");

static void Require(bool success, string scenario)
{
    if (!success) throw new InvalidOperationException(scenario);
}

sealed class Replies(params string?[] responses) : HttpMessageHandler
{
    public List<string> Hosts { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Hosts.Add(request.RequestUri!.Host);
        var response = responses[Hosts.Count - 1];
        return Task.FromResult(response is null ? new HttpResponseMessage(HttpStatusCode.TooManyRequests) :
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = response } } } })
            });
    }
}
