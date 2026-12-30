namespace Hobby_Hub.ViewModels.Site;

// One activity with the stage it has reached. The administrator and the organizer see the same stages.
public record WorkspaceActivityRow(int RequestId, int ActivityId, string Title, string Organizer, string HobbySlug,
    string ReviewStatus, bool OfferSent, DateTime? OfferStartsAt, long FeeFils, int Capacity, int Booked, long PriceFils,
    DateTime? FirstSession, DateTime? LastSession, DateTime SubmittedAt, bool OrganizerDeclined, string Type)
{
    public static readonly string[] StageNames = ["Under review", "Offer", "Publishing fee", "Ready to publish", "Published"];

    // An offer that was only prepared is still with HobbyHub. A declined request has no stage.
    public int? Stage => ReviewStatus switch
    {
        "Review" or "ChangesRequested" => 0,
        "AwaitingReply" => OfferSent ? 1 : 0,
        "AwaitingFees" => 2,
        "ReadyToPublish" => 3,
        "Published" => 4,
        _ => null
    };

    // "Declined" is saved for two cases: the organizer said no to the offer, or HobbyHub closed the request.
    public bool IsClosed => ReviewStatus == "Declined" && !OrganizerDeclined;
    public bool IsLive => ReviewStatus == "Published";
    public bool IsFinished => IsLive && LastSession <= DateTime.UtcNow;

    // After the listing date passes, only HobbyHub can continue: it updates the dates.
    public bool IsExpired => Stage is 1 or 2 or 3 && OfferStartsAt <= DateTime.UtcNow;
    // No new dates can save this activity: the organizer has to send it again.
    public bool HasMissedSession => !IsLive && FirstSession <= DateTime.UtcNow;
    public bool IsFeePaid => Stage == 3 && FeeFils > 0;
    public bool NeedsOrganizer => Stage is 1 or 2 && !IsExpired;
    public bool NeedsAdmin => Stage is 0 or 3 || IsExpired;
}

// One period of the charts. Every list has one value for each label.
public record WorkspacePeriod(string[] Labels, int[] Bookings, long[] CommissionFils, long[] HomepageFils, long[] ListingFils,
    long ShareFils, int EarlierBookings, int NewMembers);

public record WorkspaceHobby(string Name, int Bookings);

public record WorkspaceStatistics(WorkspacePeriod Weeks, WorkspacePeriod Months, IReadOnlyList<WorkspaceHobby> Hobbies, int Members);

// The numbers in the sidebar. Waiting = activities that need an answer from this side.
// Payments = organizers to pay now (administrator), or new money that arrived (organizer). Messages = new messages.
public record WorkspaceMenuView(string Name, bool IsAdmin, bool HasPhoto, int Waiting, int Payments, int Messages);

// The parts of one page. Key is the value of ?tab= in the address.
public record WorkspaceTab(string Key, string Label);
public record WorkspaceTabs(string Url, string Open, params WorkspaceTab[] Tabs);
