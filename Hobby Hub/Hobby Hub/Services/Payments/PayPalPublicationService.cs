using System.Net;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Payments;

// The organizer pays the publishing fee with PayPal. It uses the same bill and the same locks as the CliQ payment.
public class PayPalPublicationService(ApplicationDbContext database, PublicationCheckoutService bills, PayPalSandboxClient payPal)
{
    private const string Closed = "This offer can no longer be paid.";

    public async Task<PayPalStep> StartAsync(int id, int organizerId, int offerId)
    {
        if (!payPal.Enabled) return new("unavailable", "PayPal isn’t available now.");
        try
        {
            PaymentTransaction payment;
            await using (var transaction = await database.Database.BeginTransactionAsync())
            {
                if (await bills.LockCurrentOfferAsync(id, organizerId, offerId, CancellationToken.None) is not { } current)
                    return new("unavailable", Closed);
                var invoice = await bills.FindInvoiceAsync(offerId, CancellationToken.None);
                if (invoice is null)
                {
                    invoice = Activities.ActivityPublicationService.CreateInvoice(current.Offer);
                    database.Invoices.Add(invoice);
                    await database.SaveChangesAsync();
                }
                if (invoice.Status != "Issued") return new("unavailable", "This bill can no longer be paid.");

                var existing = await bills.FindPaymentAsync(invoice.InvoiceId, CancellationToken.None);
                if (existing is { Method: "PayPal", ProviderMessageId: not null } && PayPalCheckoutService.IsUnfinished(existing))
                {
                    var order = await FindOrderAsync(existing.ProviderMessageId);
                    if (order is null) existing.Status = "Expired";
                    else if (order.Status is "APPROVED" or "COMPLETED")
                    {
                        // The organizer approved it earlier and closed the page.
                        await transaction.DisposeAsync();
                        return await FinishAsync(id, organizerId, offerId);
                    }
                }
                else if (existing is { Method: "CliQ", Status: "Created" or "Pending" or "Unknown" })
                    PublicationCheckoutService.Close(existing, "PayPal");

                if (PayPalCheckoutService.IsUnfinished(existing)) payment = existing!;
                else
                {
                    payment = new PaymentTransaction
                    {
                        InvoiceId = invoice.InvoiceId, Purpose = "PublicationPayment",
                        AmountFils = invoice.ListingChargeFils + invoice.HomepageChargeFils,
                        Method = "PayPal", PaymentProvider = "PayPal", ExecutionMode = "Sandbox", Status = "Created",
                        PaymentRequestKey = Guid.NewGuid().ToString(), StartedAt = DateTime.UtcNow
                    };
                    database.PaymentTransactions.Add(payment);
                }
                await database.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            if (payment.ProviderMessageId is not null) return new("approve", "", payment.ProviderMessageId);

            var created = await payPal.CreateOrderAsync(payment.AmountFils, payment.PaymentRequestKey, "HobbyHub publishing fee");
            await database.PaymentTransactions
                .Where(row => row.TransactionId == payment.TransactionId && row.Status == "Created")
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.ProviderMessageId, created.Id)
                    .SetProperty(row => row.Status, "Pending"));
            return new("approve", "", created.Id);
        }
        catch (PayPalException)
        {
            return new("retry", PayPalCheckoutService.NoAnswer);
        }
    }

    public async Task<PayPalStep> FinishAsync(int id, int organizerId, int offerId)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();
        var current = await bills.LockCurrentOfferAsync(id, organizerId, offerId, CancellationToken.None);
        var invoice = await bills.FindInvoiceAsync(offerId, CancellationToken.None);
        // Reading again after the lock, because another tab may have changed this payment.
        if (invoice is not null) await database.Entry(invoice).ReloadAsync();
        var payment = invoice is null ? null : await bills.FindPaymentAsync(invoice.InvoiceId, CancellationToken.None);
        if (payment is not null) await database.Entry(payment).ReloadAsync();
        if (current is null)
            return payment is { Status: "Succeeded" } ? new("confirmed", "This fee is paid.") : new("unavailable", Closed);
        if (invoice is not { Status: "Issued" } || !PayPalCheckoutService.IsUnfinished(payment) || payment!.ProviderMessageId is null)
            return new("unavailable", "This PayPal payment was closed. Nothing was paid. Start again.");

        try
        {
            var order = await payPal.GetOrderAsync(payment.ProviderMessageId);
            if (order.Status == "APPROVED") order = await payPal.CaptureOrderAsync(order.Id, payment.PaymentRequestKey);
            if (order.Status != "COMPLETED") return new("pending", PayPalCheckoutService.NotApproved);
            if (order.CaptureStatus is "DECLINED" or "FAILED")
            {
                payment.Status = "Expired";
                payment.FailureReason = "PayPal declined this payment.";
                await database.SaveChangesAsync();
                await transaction.CommitAsync();
                return new("retry", PayPalCheckoutService.Declined);
            }
            if (!PayPalSandboxClient.IsPaid(order, payment)) return new("pending", PayPalCheckoutService.StillChecking);

            PayPalCheckoutService.Complete(payment, order, DateTime.UtcNow);
            invoice.Status = "Paid";
            current.Value.Request.ReviewStatus = "ReadyToPublish";
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return new("confirmed", "Payment recorded. HobbyHub can now publish your activity.");
        }
        catch (PayPalException error)
        {
            return PayPalCheckoutService.Explain(error);
        }
    }

    // Before the organizer moves to CliQ: a PayPal payment that already took the money has to be finished first.
    public async Task<bool> HasTakenMoneyAsync(PaymentTransaction? payment) =>
        PayPalCheckoutService.IsUnfinished(payment) && payment!.ProviderMessageId is not null &&
        await FindOrderAsync(payment.ProviderMessageId) is { Status: "COMPLETED" };

    private async Task<PayPalOrder?> FindOrderAsync(string orderId)
    {
        try { return await payPal.GetOrderAsync(orderId); }
        catch (PayPalException error) when (error.Status == HttpStatusCode.NotFound) { return null; }
    }
}
