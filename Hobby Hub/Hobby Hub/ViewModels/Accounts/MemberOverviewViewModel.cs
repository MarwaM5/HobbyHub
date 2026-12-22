namespace Hobby_Hub.ViewModels.Accounts;

public record MemberOverviewViewModel(string Name, string Email) : MemberIdentityViewModel(Name, Email)
{
    public bool HasProfilePhoto { get; init; }
    public string? PhoneNumber { get; init; }
    public List<MemberHobbyViewModel> Hobbies { get; init; } = [];
    public List<MemberEnrollmentViewModel> Enrollments { get; init; } = [];
    public int CommunityCount { get; init; }
    public int GoalCount { get; init; }
    public List<MemberActivityViewModel> RecentActivity { get; init; } = [];
}

public record MemberHobbyViewModel(string Name, string Category, string? Icon, DateTime SavedAt);
public record MemberEnrollmentViewModel(int ActivityId, string Title, string Type, string Delivery, DateTime BookedAt,
    DateTime? EndsAt, long PriceFils, bool IsCompleted, string? VenueAddress);
public record MemberActivityViewModel(string Title, string Detail, DateTime OccurredAt);
