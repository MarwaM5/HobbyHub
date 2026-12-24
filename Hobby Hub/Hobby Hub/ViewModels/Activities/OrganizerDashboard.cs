using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;

namespace Hobby_Hub.ViewModels.Activities;

public record OrganizerDashboard(string BusinessName, IReadOnlyList<OrganizerActivityRow> Activities, string? HeroImage);
public record OrganizerActivityRow(int RequestId, bool OfferAvailable, string Title, string Status,
    int Capacity, int ConfirmedBookings, DateTime SubmittedAt)
{
    public string StatusLabel => Status switch
    {
        "Review" => "In review",
        "AwaitingReply" => OfferAvailable ? "Offer ready" : "In review",
        "ChangesRequested" => "Changes requested",
        "AwaitingFees" => "Publication fees due",
        "ReadyToPublish" => "Ready to publish",
        "Published" => "Scheduled / published",
        _ => Status
    };
}

public record OrganizerRequestDetails(OrganizerActivityRow Activity, string Description, ActivityOffer? Offer, bool CanEditPayout, string? PayoutHolder, string? PayoutProvider, string? PayoutIdentifier)
{
    public int RequestId => Activity.RequestId;
    public string Title => Activity.Title;
    public string Status => Activity.Status;
}

public record OrganizerInvoiceRow(int RequestId, string Title, ActivityOffer Offer, Invoice? Invoice,
    PaymentTransaction? Payment)
{
    public string Number => Invoice?.InvoiceNumber ?? $"HH-PUB-{Offer.OfferId}";
    public decimal Amount => (Offer.ListingFeeFils + Offer.HomepageFeeFils) / 1000m;
    public string StatusLabel => Payment switch
    {
        { Status: "Succeeded", ExecutionMode: "Demo" } => "Payment recorded",
        { Status: "Succeeded" } => "Paid",
        { Status: "Pending" } => "Awaiting verification",
        { Status: "Unknown" } => "Payment needs review",
        { Status: "Failed" } => "Payment rejected",
        _ when Offer.PublishAt <= DateTime.UtcNow => "Deadline passed",
        _ => "Payment due"
    };
}

public record OrganizerPaymentsPage(IReadOnlyList<OrganizerInvoiceRow> Invoices, IReadOnlyList<OrganizerProceeds> Proceeds);

public record OrganizerInvoicePage(OrganizerInvoiceRow Bill, bool CanStart, bool CanCheck, bool CanSimulate, bool CanResume);
