using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.Extensions.Options;

namespace Hobby_Hub.Services.Discovery;

public class DiscoveryAiService(HttpClient client, IOptions<DiscoveryAiOptions> options)
{
    private static readonly JsonElement RecommendationResponseFormat = JsonSerializer.Deserialize<JsonElement>("""
        {
          "type": "json_schema",
          "json_schema": {
            "name": "hobbyhub_recommendations",
            "strict": true,
            "schema": {
              "type": "object",
              "additionalProperties": false,
              "required": ["recommendations"],
              "properties": {
                "recommendations": {
                  "type": "array",
                  "items": {
                    "type": "object",
                    "additionalProperties": false,
                    "required": ["hobby_id", "why_this_suggestion", "possible_first_step", "what_you_may_need", "before_a_no_spend_first_try"],
                    "properties": {
                      "hobby_id": { "type": "string" },
                      "why_this_suggestion": { "type": "string" },
                      "possible_first_step": { "type": "string" },
                      "what_you_may_need": { "type": "string" },
                      "before_a_no_spend_first_try": { "anyOf": [{ "type": "string" }, { "type": "null" }] }
                    }
                  }
                }
              }
            }
          }
        }
        """);

    private const string Instructions = """
        You are HobbyHub's Discovery analyst. Read the structured answers and eligible hobby catalog.
        Prefer hobbies with clear positive evidence. A negative answer rejects only the displayed activities.
        An unselected activity and a Not sure answer give no evidence of interest or rejection.
        Use confirmed follow-up answers to distinguish hobbies when they establish access or a preference.
        When few interests are clear, return only supported options. When many are clear, rank by practical fit.
        If the evidence remains weak, return an empty recommendations array instead of guessing.
        If answers conflict, keep the explicit restriction and explain the trade-off if recommending that hobby.

        Check each first step against the practical answers:
        - Session length is a time budget. A first step may be shorter, but never longer than the stated maximum.
          Schedule describes how often they want to repeat it. Keep the first step separate from a repeat routine.
          If the time varies or is unknown, suggest a short flexible step without claiming a specific preference.
        - Place and company are separate preferences. If they chose nearby only, suggest a nearby setup
          conditional on access. If they chose one other person only, include a concrete shared first step.
          If a hobby cannot fit those preferences, rank it lower or omit it. State any mismatch plainly.
        - Respect the selected competition preference. A no-competition first try should avoid scoring or winning.
        - A budget describes what they can spend. It gives no evidence of supplies or free local access.
          With zero new spending, phrase unknown requirements as conditions: "If you already have access to…".
          Apply this to every field, including the first step. Do not say "you already have" unless confirmed.
          If the budget is undecided, give requirements without calling the activity affordable.
          Do not assume equipment, a venue, a partner, a booking, or current prices. Omit options with no credible
          path under the member's preferences. Returning fewer suggestions is acceptable.

        Write a short reason that cites a specific activity they selected and one or two relevant practical answers.
        Give one feasible first step. Keep question codes, option IDs, and internal reasoning out of all visible text.
        Recommend zero to three distinct eligible hobby IDs in order. Return only a JSON object with
        a recommendations array. Each item requires hobby_id, why_this_suggestion, possible_first_step,
        what_you_may_need and before_a_no_spend_first_try (null when no-spend guidance does not apply).
        """;

    public async Task<DiscoveryAiResult?> AnalyzeAsync(
        IReadOnlyList<DiscoveryAiAnswer> answers, IReadOnlyList<DiscoveryHobbyViewModel> hobbies,
        CancellationToken cancellationToken)
    {
        var rejected = answers.SelectMany(answer => answer.Choices)
            .Where(choice => choice.Meaning == "Negative")
            .SelectMany(choice => choice.HobbyIds).ToHashSet();
        var eligibleHobbies = hobbies.Where(hobby => !rejected.Contains(hobby.Id)).ToList();
        var eligibleIds = eligibleHobbies.Select(hobby => hobby.Id).ToHashSet();
        var hasInterestEvidence = answers.SelectMany(answer => answer.Choices)
            .Any(choice => choice.Meaning == "Positive" && choice.HobbyIds.Any(eligibleIds.Contains));
        var hasFollowUpEvidence = answers.Any(answer => answer.QuestionId.StartsWith("follow-up-", StringComparison.Ordinal) &&
            answer.Choices.Any(choice => choice.Meaning == "Preference"));
        if (eligibleHobbies.Count == 0 || (!hasInterestEvidence && !hasFollowUpEvidence))
            return new DiscoveryAiResult([]);

        var needsNoSpendGuidance = answers.Any(answer =>
            answer.QuestionId == "C03" && answer.Choices.Any(choice => choice.Id == "zero"));

        var payload = JsonSerializer.Serialize(new { needsNoSpendGuidance, answers, eligibleHobbies },
            JsonSerializerOptions.Web);
        // Make the budget decision explicit so providers do not have to infer it from the option code.
        var instructions = needsNoSpendGuidance
            ? Instructions + "\nThis attempt has a zero-spend budget. For EVERY recommendation, fill before_a_no_spend_first_try with a non-empty sentence describing free access or supplies the member must confirm. Never return null in this field."
            : Instructions;
        return await RequestWithBackupAsync<DiscoveryAiResult>(instructions, payload,
            result => IsValid(result, eligibleHobbies, needsNoSpendGuidance), 1200, cancellationToken, needsNoSpendGuidance);
    }

    public Task<DiscoveryFollowUp?> AskFollowUpAsync(IReadOnlyList<DiscoveryAiAnswer> answers,
        CancellationToken cancellationToken)
    {
        const string instructions = """
            You are asking one short follow-up in the HobbyHub hobby finder after the interest and practical-fit questions.
            Ask only if the answer would change a recommendation. If too many hobbies fit a zero-spend preference,
            ask what relevant equipment or access the person already has. If the person is unsure about all activities,
            offer concrete beginner activities across different interests and ask which they prefer.
            Never ask for identifying information. Ask about only one missing fact. Do not repeat a bank question
            or an earlier follow-up. Skip the question if a clear conditional first step is already possible.
            Return a JSON object with prompt and options (array of 2 to 4 brief, distinct strings).
            If no question would help, return {"prompt":null,"options":[]}.
            The UI automatically adds Not sure yet, so do not add an uncertainty option yourself.
            """;
        return RequestWithBackupAsync<DiscoveryFollowUp>(instructions, JsonSerializer.Serialize(answers),
            IsValidFollowUp, 450, cancellationToken);
    }

    private static bool IsValidFollowUp(DiscoveryFollowUp question)
        => question.Options is not null &&
           (question.Prompt is null ? question.Options.Count == 0 :
            !string.IsNullOrWhiteSpace(question.Prompt) && question.Prompt.Length <= 180 &&
            question.Options.Count is >= 2 and <= 4 &&
            question.Options.All(option => !string.IsNullOrWhiteSpace(option) && option.Length <= 100) &&
            question.Options.Select(option => option.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == question.Options.Count);

    private async Task<T?> RequestWithBackupAsync<T>(string instructions, string payload,
        Func<T, bool> validate, int maxTokens, CancellationToken cancellationToken, bool needsNoSpendGuidance = false) where T : class
    {
        var settings = options.Value;
        return await RequestAsync(settings.Primary, instructions, payload, validate, maxTokens, cancellationToken, needsNoSpendGuidance)
            ?? await RequestAsync(settings.Backup, instructions, payload, validate, maxTokens, cancellationToken, needsNoSpendGuidance);
    }

    private async Task<T?> RequestAsync<T>(DiscoveryProviderOptions provider, string instructions, string payload,
        Func<T, bool> validate, int maxTokens, CancellationToken cancellationToken, bool needsNoSpendGuidance = false) where T : class
    {
        if (string.IsNullOrWhiteSpace(provider.ApiKey) || string.IsNullOrWhiteSpace(provider.Model) ||
            !Uri.TryCreate(provider.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(40));

        var body = new Dictionary<string, object>
        {
            ["model"] = provider.Model,
            ["messages"] = new[]
            {
                new { role = "system", content = instructions },
                new { role = "user", content = payload }
            },
            ["max_tokens"] = maxTokens,
            ["temperature"] = 0.2,
            ["stream"] = false
        };
        if (!string.IsNullOrWhiteSpace(provider.ReasoningEffort))
            body["reasoning_effort"] = provider.ReasoningEffort;

        if (provider.UseJsonObjectMode)
        {
            body["response_format"] = typeof(T) == typeof(DiscoveryAiResult)
                ? GetRecommendationResponseFormat(needsNoSpendGuidance)
                : new { type = "json_object" };
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey.Trim());
        request.Content = JsonContent.Create(body);

        try
        {
            using var response = await client.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode) return null;
            var completion = await response.Content.ReadFromJsonAsync<Completion>(timeout.Token);
            var content = completion?.Choices?.FirstOrDefault()?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content)) return null;
            var result = JsonSerializer.Deserialize<T>(content);
            return result is not null && validate(result) ? result : null;
        }
        catch (HttpRequestException) { return null; }
        catch (JsonException) { return null; }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }
    }

    private static object GetRecommendationResponseFormat(bool needsNoSpendGuidance)
    {
        if (!needsNoSpendGuidance) return RecommendationResponseFormat;

        // The model must fill this field for a zero-budget answer.
        var format = JsonNode.Parse(RecommendationResponseFormat.GetRawText())!;
        var fields = format["json_schema"]!["schema"]!["properties"]!["recommendations"]!["items"]!["properties"]!;
        fields["before_a_no_spend_first_try"] = new JsonObject { ["type"] = "string" };
        return format;
    }

    private static bool IsValid(DiscoveryAiResult? result, IReadOnlyList<DiscoveryHobbyViewModel> hobbies,
        bool needsNoSpendGuidance)
    {
        if (result?.Recommendations is null || result.Recommendations.Count > 3) return false;
        var eligibleIds = hobbies.Select(hobby => hobby.Id).ToHashSet();
        var seen = new HashSet<string>();
        return result.Recommendations.All(item =>
            item is not null && eligibleIds.Contains(item.HobbyId) && seen.Add(item.HobbyId) &&
            HasText(item.Why) && HasText(item.FirstStep) && HasText(item.Requirements) &&
            (!needsNoSpendGuidance || HasText(item.NoSpendGuidance)));
    }

    private static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 1200;

    private record Completion(List<Choice>? Choices);
    private record Choice(Message? Message);
    private record Message(string? Content);
}

public record DiscoveryAiAnswer(string QuestionId, string Prompt, IReadOnlyList<DiscoveryAiChoice> Choices);
public record DiscoveryAiChoice(string Id, string Label, string Meaning, IReadOnlyList<string> HobbyIds);

public record DiscoveryAiResult(
    [property: JsonPropertyName("recommendations")] List<DiscoveryAiRecommendation> Recommendations);

public record DiscoveryAiRecommendation(
    [property: JsonPropertyName("hobby_id")] string HobbyId,
    [property: JsonPropertyName("why_this_suggestion")] string Why,
    [property: JsonPropertyName("possible_first_step")] string FirstStep,
    [property: JsonPropertyName("what_you_may_need")] string Requirements,
    [property: JsonPropertyName("before_a_no_spend_first_try")] string? NoSpendGuidance);

public record DiscoveryFollowUp(
    [property: JsonPropertyName("prompt")] string? Prompt,
    [property: JsonPropertyName("options")] List<string> Options);
