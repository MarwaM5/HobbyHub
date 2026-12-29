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
public record HobiChoice(string? Tool, JsonElement Details, string? Text);

// Sends the question and the list of tools to the model. This class never reads the database and never runs a tool.
public class HobiAiClient(HttpClient client, IOptions<HobiAiOptions> options, ILogger<HobiAiClient> logger)
{
    public async Task<HobiChoice?> ChooseAsync(List<HobiMessage> messages, IReadOnlyList<HobiTool> tools, CancellationToken token) =>
        await RequestAsync("primary", options.Value.Primary, messages, tools, token)
            ?? await RequestAsync("backup", options.Value.Backup, messages, tools, token);

    private async Task<HobiChoice?> RequestAsync(string name, HobiProviderOptions provider, List<HobiMessage> messages,
        IReadOnlyList<HobiTool> tools, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(provider.Model) || !Uri.TryCreate(provider.Endpoint, UriKind.Absolute, out var endpoint)) return null;
        // Ollama runs on this computer, so it needs no key. Every other address needs HTTPS and a key.
        var isLocal = endpoint.IsLoopback;
        if (!isLocal && (endpoint.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(provider.ApiKey))) return null;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(provider.TimeoutSeconds, 5, 90)));
        var body = new Dictionary<string, object>
        {
            ["model"] = provider.Model,
            ["messages"] = messages.Select(message => new { role = message.Role, content = message.Content }),
            ["tools"] = tools.Select(tool => new
            {
                type = "function",
                function = new { name = tool.Name, description = tool.Description, parameters = tool.Details }
            }),
            ["tool_choice"] = "required",
            ["temperature"] = 0.2,
            ["max_tokens"] = 500,
            ["stream"] = false
        };
        if (!string.IsNullOrWhiteSpace(provider.ReasoningEffort)) body["reasoning_effort"] = provider.ReasoningEffort;

        try
        {
            var response = await SendAsync();
            // Busy (429): ask the other model of the same provider, then the first one again, before the slower backup.
            for (var again = 1; again <= 4 && response.StatusCode == HttpStatusCode.TooManyRequests; again++)
            {
                response.Dispose();
                await Task.Delay(TimeSpan.FromMilliseconds(500), timeout.Token);
                body["model"] = again % 2 == 1 && !string.IsNullOrWhiteSpace(provider.BusyModel) ? provider.BusyModel : provider.Model;
                response = await SendAsync();
            }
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

        async Task<HttpResponseMessage> SendAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(body) };
            if (!isLocal) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", provider.ApiKey.Trim());
            return await client.SendAsync(request, timeout.Token);
        }
    }

    // A tool that was not offered to this person is refused here, whatever the model says.
    private static HobiChoice? Read(Message? message, IReadOnlyList<HobiTool> tools)
    {
        if (message?.ToolCalls?.FirstOrDefault()?.Function is { } call)
        {
            if (tools.All(tool => tool.Name != call.Name)) return null;
            var details = JsonSerializer.Deserialize<JsonElement>(string.IsNullOrWhiteSpace(call.Arguments) ? "{}" : call.Arguments);
            return details.ValueKind == JsonValueKind.Object ? new HobiChoice(call.Name, details, null) : null;
        }
        var text = message?.Content?.Trim();
        return string.IsNullOrEmpty(text) || text.Length > 1500 ? null : new HobiChoice(null, default, text);
    }

    private record Completion(List<Choice>? Choices);
    private record Choice(Message? Message);
    private record Message(string? Content,
        [property: System.Text.Json.Serialization.JsonPropertyName("tool_calls")] List<ToolCall>? ToolCalls);
    private record ToolCall(Function? Function);
    private record Function(string? Name, string? Arguments);
}
