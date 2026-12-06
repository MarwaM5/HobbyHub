using System.Net.Http.Json;
using System.Text.Json;

namespace Hobby_Hub.Services.Payments;

public class CliqSandboxClient(HttpClient client)
{
    internal const string Gateway = "https://jpcjofsdev.apigw-az-eu.webmethods.io/";
    private const string PaymentPath = "gateway/RFC%20-%20Payment%20Initiation%20Services%20%28PIS%29/v0.4.3/PIS/";
    private const string InitiationPath = PaymentPath + "initiation";

    public Task<JsonDocument> InitiateAsync(long amountFils, Guid attemptKey, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountFils);
        ArgumentOutOfRangeException.ThrowIfEqual(attemptKey, Guid.Empty);
        var amount = new { amount = amountFils / 1000m, currency = "JOD" };
        return SendAsync(HttpMethod.Post, InitiationPath, new
        {
            groupHeader = new
            {
                batchBooking = "true",
                numberOfTrx = "1",
                paymentMethod = "DOMESTIC.CLIQ",
                totalTrxAmount = amount,
                batchPurpose = "PIS.IPS.Initiation.ecom"
            },
            instructionsInfo = new[]
            {
                new
                {
                    trxAmount = amount,
                    identifications = new { endToEnd = $"HH-{attemptKey:N}" },
                    remittanceInformation = new { unstructured = new[] { "HobbyHub activity enrollment" } }
                }
            }
        }, attemptKey, cancellationToken);
    }

    public Task<JsonDocument> GetStatusAsync(string messageId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        return SendAsync(HttpMethod.Get, $"{InitiationPath}/{Uri.EscapeDataString(messageId)}", null, null,
            cancellationToken);
    }

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, object? body, Guid? idempotencyKey,
        CancellationToken cancellationToken)
    {
        
        using var request = new HttpRequestMessage(method, new Uri(new Uri(Gateway), path));
        request.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        if (idempotencyKey.HasValue)
            request.Headers.Add("x-idempotency-key", idempotencyKey.Value.ToString());
        if (body is not null)
            request.Content = JsonContent.Create(body);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
    }
}

