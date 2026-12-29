using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Hobby_Hub.Services.Journey;
using Microsoft.Extensions.Options;

namespace Hobby_Hub.Services.Hobi;

public class HobiAiOptions
{
    public HobiProviderOptions Primary { get; set; } = new();
    public HobiProviderOptions Backup { get; set; } = new();
    // Another online provider, asked when the first one is busy. It uses the Groq key of the practice ideas when it has none of its own.
    public HobiProviderOptions Second { get; set; } = new();
    public int RequestsPerMinute { get; set; } = 8;
}

public class HobiProviderOptions : JourneyProviderOptions
{
    // Another model of the same provider, asked when Model is busy. Empty = none.
    public string BusyModel { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 18;
}

public record HobiMessage(string Role, string Content);

// What the model chose: a tool with its details, or a plain text answer.
// More = the other actions, when one message asks for several.
public record HobiChoice(string? Tool, JsonElement Details, string? Text)
{
    public List<JsonElement> More { get; init; } = [];
    // The other questions, when one message asks two different things.
    public List<HobiChoice> Also { get; init; } = [];
}

// Sends the question and the list of tools to the model. This class never reads the database and never runs a tool.
public class HobiAiClient(HttpClient client, IOptions<HobiAiOptions> options, ILogger<HobiAiClient> logger)
{
    // The order: the first provider with its two models, the second provider, and at last the model on this computer.
    public async Task<HobiChoice?> ChooseAsync(List<HobiMessage> messages, IReadOnlyList<HobiTool> tools, CancellationToken token) =>
        await RequestAsync("primary", options.Value.Primary, messages, tools, token)
            ?? await RequestAsync("second", options.Value.Second, messages, tools, token)
            ?? await RequestAsync("backup", options.Value.Backup, Shorter(messages), Fewer(tools), token);

    // Plain words without a tool. Only the online models write; the one on this computer is too slow for a second step.
    public async Task<string?> WriteAsync(List<HobiMessage> messages, CancellationToken token) =>
        (await RequestAsync("primary", options.Value.Primary, messages, [], token) ?? await RequestAsync("second", options.Value.Second, messages, [], token))?.Text;

    // The model on this computer reads a shorter text: the instructions, the last question and answer, and the new message.
    private static List<HobiMessage> Shorter(List<HobiMessage> messages) =>
        messages.Count <= 2 ? messages : [messages[0], .. messages.TakeLast(1)];

    // It also reads fewer tools. When the member seems to ask for an action, it does not need the tools that only read.
    private static IReadOnlyList<HobiTool> Fewer(IReadOnlyList<HobiTool> tools)
    {
        var isAction = tools.Any(tool => tool.Name == HobiTools.DoAction);
        return tools.Where(tool => tool.Name is not (HobiTools.ListHobbies or HobiTools.OpenPage or HobiTools.SuggestHobbies) &&
            (tool.Name != (isAction ? HobiTools.MyAccount : "") && (tool.Name != HobiTools.Explain || !isAction))).ToList();
    }

    private async Task<HobiChoice?> RequestAsync(string name, HobiProviderOptions provider, List<HobiMessage> messages,
        IReadOnlyList<HobiTool> tools, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(provider.Model) || !Uri.TryCreate(provider.Endpoint, UriKind.Absolute, out var endpoint)) return null;
        // Ollama runs on this computer, so it needs no key. Every other address needs HTTPS and a key.
        var isLocal = endpoint.IsLoopback;
        if (!isLocal && (endpoint.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(provider.ApiKey))) return null;

        var hasTwoModels = !string.IsNullOrWhiteSpace(provider.BusyModel);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(provider.TimeoutSeconds, 5, 90)));
        var body = new Dictionary<string, object>
        {
            ["model"] = provider.Model,
            ["messages"] = messages.Select(message => new { role = message.Role, content = message.Content }),
            ["temperature"] = 0.2,
            ["max_tokens"] = tools.Count > 0 ? 600 : 1200,
            ["stream"] = false
        };
        if (tools.Count > 0)
        {
            body["tools"] = tools.Select(tool => new
            {
                type = "function",
                function = new { name = tool.Name, description = tool.Description, parameters = tool.Details }
            });
            body["tool_choice"] = "required";
        }
        if (!string.IsNullOrWhiteSpace(provider.ReasoningEffort)) body["reasoning_effort"] = provider.ReasoningEffort;

        try
        {
            // Busy (429) or too slow: ask the other model of the same provider at once, then the first one again. It waits longer each time, so the provider can recover.
            var response = await SendAsync();
            for (var attempt = 1; attempt <= 4 && response is null or { StatusCode: HttpStatusCode.TooManyRequests }; attempt++)
            {
                response?.Dispose();
                await Task.Delay(TimeSpan.FromMilliseconds(500 * (attempt - 1)), timeout.Token);
                body["model"] = attempt % 2 == 1 && hasTwoModels ? provider.BusyModel : provider.Model;
                response = await SendAsync();
            }
            if (response is null) return null;
            using var answer = response;
            if (!response.IsSuccessStatusCode)
            {
                // Only the number is written down, never the question or the key.
                logger.LogWarning("Hobi's {Name} model answered with status {Status}.", name, (int)response.StatusCode);
                return null;
            }
            var completion = await response.Content.ReadFromJsonAsync<Completion>(timeout.Token);
            return Read(completion?.Choices?.FirstOrDefault()?.Message, tools);
        }
        catch (HttpRequestException) { logger.LogWarning("Hobi's {Name} model could not be reached.", name); return null; }
        catch (JsonException) { logger.LogWarning("Hobi's {Name} model sent an unreadable answer.", name); return null; }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Hobi's {Name} model took too long.", name);
            return null;
        }

        // Null = this model took more than half of the time, so the other one gets the rest.
        async Task<HttpResponseMessage?> SendAsync()
        {
            using var half = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
            if (hasTwoModels) half.CancelAfter(TimeSpan.FromSeconds(provider.TimeoutSeconds / 2.0));
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(body) };
            if (!isLocal) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey.Trim());
            try { return await client.SendAsync(request, half.Token); }
            catch (OperationCanceledException) when (!timeout.IsCancellationRequested) { return null; }
        }
    }

    // A tool that was not offered to this person is refused here, whatever the model says.
    private static HobiChoice? Read(Message? message, IReadOnlyList<HobiTool> tools)
    {
        if (message?.ToolCalls?.FirstOrDefault()?.Function is { } call)
        {
            if (tools.All(tool => tool.Name != call.Name)) return null;
            var details = message.ToolCalls.Where(item => item.Function?.Name == call.Name).Take(4)
                .Select(item => JsonSerializer.Deserialize<JsonElement>(string.IsNullOrWhiteSpace(item.Function!.Arguments) ? "{}" : item.Function.Arguments))
                .Where(item => item.ValueKind == JsonValueKind.Object).ToList();
            if (details.Count == 0) return null;
            // Two questions in one message: another tool, or the same tool with other details. Only tools that read.
            var others = message.ToolCalls.Where(item => item.Function?.Name is HobiTools.MyAccount or HobiTools.FindClasses or HobiTools.Explain &&
                    tools.Any(tool => tool.Name == item.Function.Name)).Skip(call.Name is HobiTools.MyAccount or HobiTools.FindClasses or HobiTools.Explain ? 1 : 0).Take(2)
                .Select(item => new HobiChoice(item.Function!.Name, JsonSerializer.Deserialize<JsonElement>(string.IsNullOrWhiteSpace(item.Function.Arguments) ? "{}" : item.Function.Arguments), null))
                .Where(item => item.Details.ValueKind == JsonValueKind.Object).ToList();
            return new HobiChoice(call.Name, details[0], null) { More = details.Skip(1).ToList(), Also = others };
        }
        var text = message?.Content?.Trim();
        return string.IsNullOrEmpty(text) || text.Length > 5000 ? null : new HobiChoice(null, default, text);
    }

    private record Completion(List<Choice>? Choices);
    private record Choice(Message? Message);
    private record Message(string? Content,
        [property: System.Text.Json.Serialization.JsonPropertyName("tool_calls")] List<ToolCall>? ToolCalls);
    private record ToolCall(Function? Function);
    private record Function(string? Name, string? Arguments);
}
