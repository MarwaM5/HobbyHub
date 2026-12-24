using System.Net.Http.Json;
using System.Text.Json;

namespace Hobby_Hub.Services.Payments;

public class CliqSandboxClient(HttpClient client)
{
    internal const string Gateway = "https://jpcjofsdev.apigw-az-eu.webmethods.io/";
    private const string PaymentPath = "gateway/RFC%20-%20Payment%20Initiation%20Services%20%28PIS%29/v0.4.3/PIS/";
    private const string InitiationPath = PaymentPath + "initiation";

    public Task<JsonDocument> InitiateAsync(long amountFils, Guid attemptKey, CancellationToken cancellationToken,
        string? recipientIban = null, string? description = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountFils);
        ArgumentOutOfRangeException.ThrowIfEqual(attemptKey, Guid.Empty);
        var amount = new { amount = amountFils / 1000m, currency = "JOD" };
        var instruction = new Dictionary<string, object>
        {
            ["trxAmount"] = amount,
            ["identifications"] = new { endToEnd = $"HH-{attemptKey:N}" },
            ["remittanceInformation"] = new
            {
                unstructured = new[] { description ?? (recipientIban is null ? "HobbyHub activity enrollment" : "HobbyHub sandbox organizer payout") }
            }
        };
        if (recipientIban is not null)
            instruction["accounts"] = new[] { new { accountType = "cdtrAcct", mainRoute = new { schema = "IBAN", address = recipientIban } } };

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
            instructionsInfo = new[] { instruction }
        }, attemptKey, cancellationToken);
    }

    public Task<JsonDocument> GetStatusAsync(string messageId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        return SendAsync(HttpMethod.Get, $"{InitiationPath}/{Uri.EscapeDataString(messageId)}", null, null,
            cancellationToken);
    }

    public Task<JsonDocument> ConfirmAsync(long amountFils, Guid attemptKey, string instructionId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instructionId);
        var amount = new { amount = amountFils / 1000m, currency = "JOD" };

        // Initiation and confirmation each need a stable, distinct idempotency key.
        var keyBytes = attemptKey.ToByteArray();
        keyBytes[0] ^= 0x80;
        return SendAsync(HttpMethod.Post, PaymentPath + "instruction/confirmation", new
        {
            groupHeader = new
            {
                batchBooking = "true",
                numberOfTrx = "1",
                paymentMethod = "DOMESTIC.CLIQ",
                totalTrxAmount = amount,
                batchPurpose = "PIS.IPS.Initiation.ecom"
            },
            confirmationInfo = new[] { new { instructionId, trxAmount = amount } }
        }, new Guid(keyBytes), cancellationToken);
    }

    // The sandbox accepts any instruction ID, so an accepted confirmation is not proof that money moved.
    public async Task<bool> IsConfirmationAcceptedAsync(long amountFils, Guid attemptKey, string instructionId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await ConfirmAsync(amountFils, attemptKey, instructionId, cancellationToken);
            return CliqCheckoutService.ReadIdentifier(response.RootElement, "totalResult") == "Accepted" &&
                CliqCheckoutService.ReadIdentifier(response.RootElement, "confirmationId") is not null;
        }
        catch (Exception error) when (error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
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

