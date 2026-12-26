using System.Net;
using System.Text.Json;
using Hobby_Hub.Services.Payments;

using var handler = new SandboxHandler();
using var http = new HttpClient(handler);
var client = new CliqSandboxClient(http);
var attempt = Guid.Parse("eb2badc7-7593-40a3-98b0-3117533420df");

using var first = await client.InitiateAsync(5125, attempt, CancellationToken.None);
using var retry = await client.InitiateAsync(5125, attempt, CancellationToken.None);
using var statusResponse = await client.GetStatusAsync("sample ID/1", CancellationToken.None);
Require(first.RootElement.GetProperty("messageId").GetString() == "sample ID/1", "Response was not parsed");

var firstRequest = handler.Requests[0];
var retryRequest = handler.Requests[1];
var statusRequest = handler.Requests[2];
Require(firstRequest.Url.StartsWith("https://jpcjofsdev.apigw-az-eu.webmethods.io/"), "Expected development gateway");
Require(firstRequest.Url.EndsWith("/PIS/initiation"), "Wrong initiation path");
Require(firstRequest.Key == attempt.ToString() && retryRequest.Key == firstRequest.Key, "Retries must reuse the stored key");
Require(firstRequest.InteractionId != retryRequest.InteractionId, "Requests must have separate interaction IDs");
Require(statusRequest.Method == HttpMethod.Get && statusRequest.Key is null &&
    statusRequest.Url.EndsWith("/PIS/initiation/sample%20ID%2F1"), "Status lookup must encode the provider ID");
using var payload = JsonDocument.Parse(firstRequest.Body);
var header = payload.RootElement.GetProperty("groupHeader");
var total = header.GetProperty("totalTrxAmount");
var instruction = payload.RootElement.GetProperty("instructionsInfo")[0];
Require(header.GetProperty("paymentMethod").GetString() == "DOMESTIC.CLIQ", "Expected CliQ");
Require(total.GetProperty("amount").GetDecimal() == 5.125m && total.GetProperty("currency").GetString() == "JOD",
    "Amount must use exact fils and JOD");
Require(instruction.GetProperty("trxAmount").GetRawText() == total.GetRawText(), "Instruction amount must equal header amount");
Require(instruction.GetProperty("identifications").GetProperty("endToEnd").GetString() == $"HH-{attempt:N}",
    "Correlation must use the stored attempt key");
Console.WriteLine("PASS: Sandbox host, paths, JOD and exact fils, retries, correlation, and status lookup.");

await PayPalChecks.RunAsync();

if (Environment.GetEnvironmentVariable("HOBBYHUB_PAID_TEST_SQL") is { Length: > 0 } connectionString)
    await PaidEnrollmentChecks.RunAsync(connectionString);

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class SandboxHandler : HttpMessageHandler
{
    public List<(HttpMethod Method, string Url, string? Key, string InteractionId, string Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        request.Headers.TryGetValues("x-idempotency-key", out var keys);
        Requests.Add((request.Method, request.RequestUri!.AbsoluteUri, keys?.Single(),
            request.Headers.GetValues("x-interactions-id").Single(), body));
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"messageId":"sample ID/1","totalResult":"test-response"}""")
        };
    }
}
