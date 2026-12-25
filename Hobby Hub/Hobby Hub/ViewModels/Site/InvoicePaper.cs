namespace Hobby_Hub.ViewModels.Site;

public record InvoiceLine(string Name, string Detail, long AmountFils);

// One printable A4 page: a publishing invoice, a payout statement or a booking receipt.
public record InvoicePaper(string Number, string Kind, string Title, string ToLabel, string[] To,
    IReadOnlyList<InvoiceLine> Lines, DateTime? PaidAt, DateTime? DueAt, string? Method, string? Reference, bool IsTest,
    string ContactEmail)
{
    public long TotalFils => Lines.Sum(line => line.AmountFils);
    public bool IsPaid => PaidAt is not null;
}
