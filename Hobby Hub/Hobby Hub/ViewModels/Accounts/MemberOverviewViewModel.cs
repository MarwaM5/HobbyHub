namespace Hobby_Hub.ViewModels.Accounts;

public record MemberOverviewViewModel(string Name, string Email) : MemberIdentityViewModel(Name, Email)
{
    public bool HasProfilePhoto { get; init; }
    public string? PhoneNumber { get; init; }
    public List<MemberHobbyViewModel> Hobbies { get; init; } = [];
    public List<MemberEnrollmentViewModel> Enrollments { get; init; } = [];
    public int CommunityCount { get; init; }
    public int GoalCount { get; init; }
    public List<MemberGoalViewModel> RecentGoals { get; init; } = [];
    public List<MemberCommunityPostViewModel> CommunityPosts { get; init; } = [];
}

public record MemberHobbyViewModel(string Name, string Category, string? Icon, DateTime SavedAt,
    string Slug, string CategorySlug, string? CategoryIcon, bool HasCommunity);
public record MemberEnrollmentViewModel(int ActivityId, string Title, string Type, string Delivery, DateTime BookedAt,
    DateTime? EndsAt, long PriceFils, bool IsCompleted, string? VenueAddress, decimal? VenueLatitude, decimal? VenueLongitude,
    DateTime? NextStartsAt, string? Picture, int EnrollmentId);
public record MemberGoalViewModel(string Title, int StepCount, int CompletedStepCount, string? NextStep);
public record MemberCommunityPostViewModel(int PostId, string Author, string Hobby, string HobbySlug, string Body,
    int ReplyCount, DateTime WrittenAt);
