using System.Net;
using System.Text.Json;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

// Checks the PayPal client without the internet. The keys are only sample words.
internal static class PayPalChecks
{
    public static PayPalSandboxClient CreateClient(HttpClient http, string? secret = null, string? endpoint = null)
    {
        var app = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        app.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["PayPalSandbox:Endpoint"] = endpoint ?? "https://api-m.sandbox.paypal.com/",
            ["PayPalSandbox:ClientId"] = "sample-id", ["PayPalSandbox:ClientSecret"] = secret
        });
        return new PayPalSandboxClient(http, app.Configuration, app.Environment, NullLogger<PayPalSandboxClient>.Instance);
    }

    public static async Task RunAsync()
    {
        using var handler = new PayPalHandler();
        using var http = new HttpClient(handler);
        var client = CreateClient(http, "sample-secret");
        Require(client.Enabled, "PayPal is offered when both keys are saved");
        Require(!CreateClient(http).Enabled, "PayPal is hidden without the secret");
        Require(!CreateClient(http, "sample-secret", "https://api-m.paypal.com/").Enabled, "The live PayPal address is refused");

        Require(PayPalSandboxClient.ToUsd(15000) == 21.15m && PayPalSandboxClient.ToUsd(14458) == 20.39m,
            "The dollar amount has two decimals");

        var payment = new PaymentTransaction { AmountFils = 15000, PaymentRequestKey = "key-1", ProviderMessageId = "ORDER1" };
        await client.CreateOrderAsync(payment.AmountFils, payment.PaymentRequestKey, "Sample");
        await client.CreateOrderAsync(payment.AmountFils, payment.PaymentRequestKey, "Sample");
        var orders = handler.Requests.Where(request => request.Path == "/v2/checkout/orders").ToList();
        Require(handler.Requests.All(request => request.Host == "api-m.sandbox.paypal.com"), "Every request goes to the sandbox");
        Require(orders.Count == 2 && orders.All(request => request.Key == "key-1"), "A repeated order keeps the same key");
        using var body = JsonDocument.Parse(orders[0].Body);
        var unit = body.RootElement.GetProperty("purchase_units")[0];
        Require(unit.GetProperty("amount").GetProperty("value").GetString() == "21.15" &&
            unit.GetProperty("custom_id").GetString() == "key-1", "The order has the server amount and the payment key");

        var paid = new PayPalOrder("ORDER1", "COMPLETED", "key-1", "CAPTURE1", "COMPLETED", "USD", 21.15m);
        Require(PayPalSandboxClient.IsPaid(paid, payment), "A complete matching payment is accepted");
        PayPalOrder[] refused =
        [
            paid with { Status = "APPROVED" }, paid with { CaptureStatus = "PENDING" }, paid with { Amount = 0.01m },
            paid with { Currency = "EUR" }, paid with { RequestKey = "another" }, paid with { Id = "ORDER2" }
        ];
        Require(refused.All(order => !PayPalSandboxClient.IsPaid(order, payment)), "Anything that does not match is refused");
        Console.WriteLine("PASS: PayPal sandbox address, keys, dollar amount, repeated order, and payment matching.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class PayPalHandler : HttpMessageHandler
    {
        public List<(string Host, string Path, string? Key, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            request.Headers.TryGetValues("PayPal-Request-Id", out var keys);
            Requests.Add((request.RequestUri!.Host, request.RequestUri.AbsolutePath, keys?.Single(),
                request.Content is null ? "" : await request.Content.ReadAsStringAsync(token)));
            var isToken = request.RequestUri.AbsolutePath == "/v1/oauth2/token";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(isToken ? """{"access_token":"sample"}""" : """{"id":"ORDER1","status":"CREATED"}""")
            };
        }
    }
}
