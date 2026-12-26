using Hobby_Hub.Services.Payments;

namespace Hobby_Hub.ViewModels.Site;

public record InvoiceLine(string Name, string Detail, long AmountFils);

// One printable A4 page. PaidBy gave the money, PaidTo received it, and Reason says it in one sentence.
public record InvoicePaper(string Number, string Kind, string Title, string Reason, string[] PaidBy, string[] PaidTo,
    IReadOnlyList<InvoiceLine> Lines, DateTime? PaidAt, DateTime? DueAt, string? Method, string? Reference, bool IsTest,
    string ContactEmail)
{
    public long TotalFils => Lines.Sum(line => line.AmountFils);
    public bool IsPaid => PaidAt is not null;
    // PayPal takes dollars, so its receipts also show what it charged.
    public string? PaidInUsd => IsPaid && Method == "PayPal" ? $"USD {PayPalSandboxClient.UsdText(TotalFils)}" : null;
}
