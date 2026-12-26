using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;

namespace Hobby_Hub.ViewModels.Activities;

// PaidFils was already transferred to the organizer. ComingFils is paid after the last session.
public record OrganizerDashboard(string BusinessName, IReadOnlyList<WorkspaceActivityRow> Activities,
    WorkspaceStatistics Statistics, long PaidFils, long ComingFils);

public record OrganizerActivitiesPage(IReadOnlyList<WorkspaceActivityRow> Activities, string Filter)
{
    public static bool Matches(WorkspaceActivityRow row, string filter) => filter switch
    {
        "you" => row.NeedsOrganizer,
        "wait" => row.NeedsAdmin,
        "live" => row.IsLive,
        _ => true
    };
}

public record OrganizerRequestDetails(WorkspaceActivityRow Row, Activity Activity, IReadOnlyList<ActivitySession> Sessions,
    ActivityOffer? Offer, PaymentTransaction? Payment, bool CanEditPayout, string? PayoutHolder, string? PayoutProvider,
    string? PayoutIdentifier, OrganizerConversation? Conversation, IReadOnlyList<ActivityChange> Changes);

// Update is null when the organizer wrote the message.
public record OrganizerMessageLine(string Subject, string Text, DateTime At, OrganizerUpdate? Update);

// The lines go from the oldest to the newest.
public record OrganizerConversation(string Subject, IReadOnlyList<OrganizerMessageLine> Lines)
{
    public int? RequestId => Lines.LastOrDefault(line => line.Update?.RequestId is not null)?.Update?.RequestId;
    // What the organizer reads again in the reply window.
    public string LastFromHobbyHub => Lines.LastOrDefault(line => line.Update is not null && line.Text != "")?.Text ?? "";
}

public record OrganizerInvoiceRow(int RequestId, string Title, ActivityOffer Offer, Invoice? Invoice,
    PaymentTransaction? Payment, string HobbySlug)
{
    public string Number => Invoice?.InvoiceNumber ?? $"HH-PUB-{Offer.OfferId}";
    public decimal Amount => (Offer.ListingFeeFils + Offer.HomepageFeeFils) / 1000m;
    public bool IsPaid => Payment is { Status: "Succeeded" };
    public bool CanStillPay => !IsPaid && Payment?.Status is not "Failed" &&
        !ActivityOfferService.HasExpired(Offer.PublishAt, DateTime.UtcNow);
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

public record OrganizerPaymentsPage(IReadOnlyList<OrganizerInvoiceRow> Invoices, IReadOnlyList<OrganizerProceeds> Proceeds,
    IReadOnlyDictionary<int, WorkspaceActivityRow> Activities);

public record OrganizerInvoicePage(OrganizerInvoiceRow Bill, InvoicePaper Paper, bool CanStart, bool CanCheck, bool CanSimulate, bool CanResume, PayPalOption? PayPal);

// Prices the organizer reads on the fee guide and in the activity form.
public record OrganizerFeesPage(SiteRates Rates);
