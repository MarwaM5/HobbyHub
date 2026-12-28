using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.Extensions.Options;

namespace Hobby_Hub.Services.Discovery;

public class DiscoveryAiService(HttpClient client, IOptions<DiscoveryAiOptions> options, ILogger<DiscoveryAiService> logger)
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

    // Arabic letters stay as they are instead of \u codes, so the request is shorter.
    internal static readonly JsonSerializerOptions ReadableJson = new(JsonSerializerOptions.Web)
    { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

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

        Look at all the answers together before you choose. Find what the selected activities share, such as making
        something by hand, moving, calm focus, music or playing with others.
        mostImportantNow is what they said matters most. It decides the order, and the first reason must use it.
        Prefer hobbies that match that pattern AND the time, place, company and budget over hobbies that were only ticked.
        When several hobbies fit, choose three that differ from each other, with the strongest fit first.

        Write the reason in two or three short sentences that show this thinking: name what their answers have in common,
        connect it to what this hobby is really like, and say which one or two practical answers it fits.
        Talk to the reader warmly, like a friend who knows hobbies. Start each reason differently, and never with
        "You answered", "You chose" or "You selected". Do not only repeat that they selected it.
        An example of the style, for a hobby that is not in the catalog: "Patience and small details run through
        your answers. Origami rewards exactly that: every fold is a tiny decision, and in fifteen quiet minutes at
        home you have something finished in your hand."
        Never write a sentence that would fit any other hobby or person.
        Do not describe their personality, and do not explain the order of the list.
        Give one feasible first step. Keep question codes, option IDs, and internal reasoning out of all visible text.
        Recommend zero to three distinct eligible hobby IDs in order. Return only a JSON object with
        a recommendations array. Each item requires hobby_id, why_this_suggestion, possible_first_step,
        what_you_may_need and before_a_no_spend_first_try (null when no-spend guidance does not apply).
        """;

    // Journey ideas use the same style.
    internal const string ArabicStyle = "simple, warm, natural Modern Standard Arabic, as an Arab writer would say it and not word for word from English. " +
        "Address the reader in the masculine singular. Use only Arabic letters: jogging is هرولة, a crochet hook is صنارة, padel is بادل";

    public async Task<DiscoveryAiResult?> AnalyzeAsync(
        IReadOnlyList<DiscoveryAiAnswer> answers, IReadOnlyList<DiscoveryHobbyViewModel> hobbies, bool arabic,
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

        var mostImportantNow = answers.Where(answer => answer.QuestionId.StartsWith("follow-up-", StringComparison.Ordinal))
            .SelectMany(answer => answer.Choices).Where(choice => choice.Meaning == "Preference")
            .Select(choice => choice.Label).ToList();
        var payload = JsonSerializer.Serialize(new { needsNoSpendGuidance, mostImportantNow, answers, eligibleHobbies },
            JsonSerializerOptions.Web);
        // Make the budget decision explicit so providers do not have to infer it from the option code.
        var instructions = needsNoSpendGuidance
            ? Instructions + "\nThis attempt has a zero-spend budget. For EVERY recommendation, fill before_a_no_spend_first_try with a non-empty sentence describing free access or supplies the member must confirm. Never return null in this field."
            : Instructions;
        if (arabic) instructions += $"\nWrite every text value in {ArabicStyle}. Keep the JSON names and hobby_id in English.";
        return await RequestWithBackupAsync<DiscoveryAiResult>(instructions, payload,
            result => IsValid(result, eligibleHobbies, needsNoSpendGuidance), 2000, cancellationToken, needsNoSpendGuidance);
    }

    // The member changed the language of the page: the same suggestions in the other language, never new ones.
    public async Task<DiscoveryAiResult?> TranslateAsync(DiscoveryAiResult result, bool arabic, CancellationToken cancellationToken)
    {
        if (result.Recommendations.Count == 0) return result;
        var instructions = $"""
            Translate the text values of this JSON object into {(arabic ? ArabicStyle : "simple, natural English")}.
            Keep the meaning, the order, the JSON names, every hobby_id and every null exactly as they are.
            Return only the JSON object.
            """;
        var hobbyIds = result.Recommendations.Select(item => item.HobbyId).ToList();
        var hasNoSpendGuidance = result.Recommendations.All(item => HasText(item.NoSpendGuidance));
        return await RequestWithBackupAsync<DiscoveryAiResult>(instructions, JsonSerializer.Serialize(result, ReadableJson),
            translated => HasCompleteTexts(translated, hasNoSpendGuidance) &&
                translated.Recommendations.Select(item => item.HobbyId).SequenceEqual(hobbyIds),
            2000, cancellationToken, hasNoSpendGuidance);
    }

    public Task<DiscoveryFollowUp?> AskFollowUpAsync(IReadOnlyList<DiscoveryAiAnswer> answers,
        CancellationToken cancellationToken)
    {
        const string instructions = """
            You are asking one short follow-up in the HobbyHub hobby finder after the interest and practical-fit questions.
            Ask only if the answer would change a recommendation.
            - When they like many activities, ask what matters most to them now. Every option must describe a real
              difference between activities they selected, and must lead to at least one of those activities.
            - When many hobbies fit a zero-spend preference, ask what relevant equipment or access they already have.
            - When they are unsure about all activities, always ask: offer four concrete beginner activities
              from clearly different interests, in everyday words. Returning no question is not allowed in this case.
            Never ask for identifying information. Ask about only one missing fact. Do not repeat a bank question.
            If the answers already include a follow-up, a second question is allowed only about a different subject
            that depends on that answer. Otherwise return no question.
            The person can choose more than one option, so the options must not contradict each other.
            Write the question twice with the same meaning, in English and in simple, natural Modern Standard Arabic
            (masculine singular, no English words). Both lists have the same options in the same order.
            Return a JSON object: {"english":{"prompt":"","options":[]},"arabic":{"prompt":"","options":[]}}
            with 2 to 4 brief, distinct options in each list.
            If no question would help, return {"english":null,"arabic":null}.
            The UI automatically adds Not sure yet, so do not add an uncertainty option yourself.
            """;
        return RequestWithBackupAsync<DiscoveryFollowUp>(instructions, JsonSerializer.Serialize(answers),
            IsValidFollowUp, 700, cancellationToken);
    }

    private static bool IsValidFollowUp(DiscoveryFollowUp question)
    {
        // No text in both languages means the analyst does not need another question.
        if (question.English is null && question.Arabic is null) return true;
        return IsValidQuestion(question.English) && IsValidQuestion(question.Arabic) &&
            question.English!.Options.Count == question.Arabic!.Options.Count;
    }

    private static bool IsValidQuestion(DiscoveryFollowUpText? text)
        => text?.Options is not null && !string.IsNullOrWhiteSpace(text.Prompt) && text.Prompt.Length <= 180 &&
           text.Options.Count is >= 2 and <= 4 &&
           text.Options.All(option => !string.IsNullOrWhiteSpace(option) && option.Length <= 100) &&
           text.Options.Select(option => option.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == text.Options.Count;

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
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Discovery AI: {Host} answered {Status}.", endpoint.Host, (int)response.StatusCode);
                return null;
            }
            var completion = await response.Content.ReadFromJsonAsync<Completion>(timeout.Token);
            var content = completion?.Choices?.FirstOrDefault()?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content)) return null;
            // Some models write a few words or a code mark around the JSON object.
            var start = content.IndexOf('{');
            var end = content.LastIndexOf('}');
            var result = start < 0 || end < start ? null : JsonSerializer.Deserialize<T>(content[start..(end + 1)]);
            if (result is not null && validate(result)) return result;
            logger.LogWarning("Discovery AI: the answer of {Host} did not pass the checks.", endpoint.Host);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning("Discovery AI: {Host} failed with {Error}.", endpoint.Host, error.GetType().Name);
        }
        return null;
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
        if (!HasCompleteTexts(result, needsNoSpendGuidance)) return false;
        var eligibleIds = hobbies.Select(hobby => hobby.Id).ToHashSet();
        var seen = new HashSet<string>();
        return result!.Recommendations.All(item => eligibleIds.Contains(item.HobbyId) && seen.Add(item.HobbyId));
    }

    private static bool HasCompleteTexts(DiscoveryAiResult? result, bool needsNoSpendGuidance) =>
        result?.Recommendations is { Count: <= 3 } rows && rows.All(item => item is not null &&
            HasText(item.Why) && HasText(item.FirstStep) && HasText(item.Requirements) &&
            (!needsNoSpendGuidance || HasText(item.NoSpendGuidance)));

    private static bool HasText(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 1200 && !value.Any(IsForeignLetter);

    // A model sometimes slips a letter of a third language into an Arabic word.
    private static bool IsForeignLetter(char letter) => char.IsLetter(letter) &&
        !(letter <= '\u024F' || letter is (>= '\u0600' and <= '\u06FF') or (>= '\u0750' and <= '\u077F') or (>= '\uFB50' and <= '\uFEFF'));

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
    [property: JsonPropertyName("english")] DiscoveryFollowUpText? English,
    [property: JsonPropertyName("arabic")] DiscoveryFollowUpText? Arabic);

public record DiscoveryFollowUpText(
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("options")] List<string> Options);
