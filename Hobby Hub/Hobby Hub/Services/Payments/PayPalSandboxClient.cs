using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hobby_Hub.Models;

namespace Hobby_Hub.Services.Payments;

// Talks to PayPal Sandbox. Only the server knows the secret, so the browser can never decide that a payment is finished.
public class PayPalSandboxClient(HttpClient client, IConfiguration configuration, IWebHostEnvironment environment,
    ILogger<PayPalSandboxClient> logger)
{
    // PayPal does not take Jordanian dinars. The dinar has a fixed price in dollars, so one constant is enough.
    internal const decimal UsdPerJod = 1.41m;
    private const string LiveHost = "api-m.paypal.com";

    private readonly string endpoint = configuration["PayPalSandbox:Endpoint"] ?? "https://api-m.sandbox.paypal.com/";
    private readonly string? secret = configuration["PayPalSandbox:ClientSecret"];
    private string? accessToken;

    public string? ClientId { get; } = configuration["PayPalSandbox:ClientId"];

    // PayPal is offered only in Development, after both keys are saved in User Secrets, and never with real money.
    public bool Enabled => environment.IsDevelopment() && !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(secret) && new Uri(endpoint).Host != LiveHost;

    public static decimal ToUsd(long amountFils) =>
        Math.Round(amountFils / 1000m * UsdPerJod, 2, MidpointRounding.AwayFromZero);

    // The same key returns the same order, so a second click never creates a second order.
    public async Task<PayPalOrder> CreateOrderAsync(long amountFils, string requestKey, string description)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountFils);
        using var json = await SendAsync(HttpMethod.Post, "v2/checkout/orders", new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new { custom_id = requestKey, description, amount = Money(amountFils) }
            },
            payment_source = new
            {
                paypal = new
                {
                    experience_context = new
                    {
                        brand_name = "HobbyHub", shipping_preference = "NO_SHIPPING", user_action = "PAY_NOW"
                    }
                }
            }
        }, requestKey);
        return ReadOrder(json.RootElement);
    }

    public async Task<PayPalOrder> GetOrderAsync(string orderId)
    {
        using var json = await SendAsync(HttpMethod.Get, $"v2/checkout/orders/{Uri.EscapeDataString(orderId)}");
        return ReadOrder(json.RootElement);
    }

    // Takes the money of an approved order, then reads the order again to see what PayPal saved.
    public async Task<PayPalOrder> CaptureOrderAsync(string orderId, string requestKey)
    {
        using var json = await SendAsync(HttpMethod.Post, $"v2/checkout/orders/{Uri.EscapeDataString(orderId)}/capture",
            new { }, $"capture-{requestKey}");
        return await GetOrderAsync(orderId);
    }

    // Sends money from the HobbyHub sandbox account to the organizer. The same key never sends it twice.
    public async Task<string> SendPayoutAsync(long amountFils, string email, string requestKey)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountFils);
        try
        {
            using var json = await SendAsync(HttpMethod.Post, "v1/payments/payouts", PayoutBody(amountFils, email, requestKey), requestKey);
            return Text(json.RootElement.GetProperty("batch_header"), "payout_batch_id") ?? throw new PayPalException();
        }
        // The first press already sent this payment. PayPal refuses a second one and names the first, so its status is read instead.
        catch (PayPalException error) when (error.FirstBatchId is not null)
        {
            return error.FirstBatchId;
        }
    }

    private static object PayoutBody(long amountFils, string email, string requestKey) => new
    {
        sender_batch_header = new { sender_batch_id = requestKey, email_subject = "Your HobbyHub earnings" },
        items = new[]
        {
            new
            {
                recipient_type = "EMAIL", receiver = email, sender_item_id = requestKey,
                note = "HobbyHub activity earnings",
                amount = new { currency = "USD", value = UsdText(amountFils) }
            }
        }
    };

    // The answer to a repeated payment has a link to the first one: .../v1/payments/payouts/ABC123
    internal static string? FirstBatchIn(string answer) =>
        answer.Contains("sender_batch_id already exists", StringComparison.OrdinalIgnoreCase) &&
        Regex.Match(answer.Replace("\\/", "/"), "/v1/payments/payouts/(?<id>[A-Za-z0-9]{8,40})\"") is { Success: true } link ? link.Groups["id"].Value : null;

    public async Task<PayPalPayout> GetPayoutAsync(string batchId)
    {
        using var json = await SendAsync(HttpMethod.Get, $"v1/payments/payouts/{Uri.EscapeDataString(batchId)}");
        // PayPal adds the item a moment after it accepts the batch.
        if (!json.RootElement.TryGetProperty("items", out var items) || items.GetArrayLength() != 1)
            return new(null, "PENDING", null, null, null);
        var item = items[0];
        var sent = item.GetProperty("payout_item");
        var amount = sent.GetProperty("amount");
        return new(Text(item, "payout_item_id"), Text(item, "transaction_status") ?? "PENDING", Text(sent, "receiver"),
            Text(amount, "currency"), decimal.Parse(Text(amount, "value")!, System.Globalization.CultureInfo.InvariantCulture));
    }

    public async Task CancelPayoutAsync(string itemId)
    {
        using var json = await SendAsync(HttpMethod.Post,
            $"v1/payments/payouts-item/{Uri.EscapeDataString(itemId)}/cancel", new { });
    }

    // True only when PayPal has the full amount of this exact payment.
    public static bool IsPaid(PayPalOrder order, PaymentTransaction payment) =>
        order.Status == "COMPLETED" && order.CaptureStatus == "COMPLETED" && order.CaptureId is not null &&
        order.Id == payment.ProviderMessageId && order.RequestKey == payment.PaymentRequestKey &&
        order.Currency == "USD" && order.Amount == ToUsd(payment.AmountFils);

    internal static string UsdText(long amountFils) =>
        ToUsd(amountFils).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    private static object Money(long amountFils) => new { currency_code = "USD", value = UsdText(amountFils) };

    private static PayPalOrder ReadOrder(JsonElement root)
    {
        var id = Text(root, "id") ?? throw new PayPalException();
        var status = Text(root, "status") ?? "";
        if (!root.TryGetProperty("purchase_units", out var units) || units.GetArrayLength() != 1 ||
            !units[0].TryGetProperty("payments", out var payments) ||
            !payments.TryGetProperty("captures", out var captures) || captures.GetArrayLength() == 0)
            return new(id, status);

        var capture = captures[captures.GetArrayLength() - 1];
        var amount = capture.GetProperty("amount");
        return new(id, status, Text(capture, "custom_id") ?? Text(units[0], "custom_id"), Text(capture, "id"),
            Text(capture, "status"), Text(amount, "currency_code"),
            decimal.Parse(Text(amount, "value")!, System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, object? body = null, string? requestKey = null)
    {
        accessToken ??= await ReadAccessTokenAsync();
        using var request = new HttpRequestMessage(method, new Uri(new Uri(endpoint), path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (requestKey is not null) request.Headers.Add("PayPal-Request-Id", requestKey);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await ReadAsync(request);
    }

    private async Task<string> ReadAccessTokenAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(endpoint), "v1/oauth2/token"));
        var keys = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{secret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", keys);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using var json = await ReadAsync(request);
        return Text(json.RootElement, "access_token") ?? throw new PayPalException();
    }

    // Every problem becomes one PayPalException. The log keeps PayPal's own error name, never a key.
    private async Task<JsonDocument> ReadAsync(HttpRequestMessage request)
    {
        try
        {
            using var response = await client.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode) return JsonDocument.Parse(text);

            using var problem = JsonDocument.Parse(text);
            var issue = problem.RootElement.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array &&
                details.GetArrayLength() > 0 ? Text(details[0], "issue") : null;
            issue ??= Text(problem.RootElement, "name") ?? Text(problem.RootElement, "error");
            logger.LogWarning("PayPal Sandbox answered {Status} {Issue} to {Path}.", (int)response.StatusCode, issue,
                request.RequestUri!.AbsolutePath);
            throw new PayPalException(response.StatusCode, issue, FirstBatchIn(text));
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("PayPal Sandbox did not return a usable answer: {ErrorType}.", error.GetType().Name);
            throw new PayPalException();
        }
    }
}

public record PayPalOrder(string Id, string Status, string? RequestKey = null, string? CaptureId = null,
    string? CaptureStatus = null, string? Currency = null, decimal? Amount = null);

public record PayPalPayout(string? ItemId, string Status, string? Receiver, string? Currency, decimal? Amount);

// Without a status code, PayPal did not answer.
public class PayPalException(HttpStatusCode? status = null, string? issue = null, string? firstBatchId = null) : Exception("PayPal Sandbox did not finish the request.")
{
    public HttpStatusCode? Status { get; } = status;
    public string? Issue { get; } = issue;
    public string? FirstBatchId { get; } = firstBatchId;
}
