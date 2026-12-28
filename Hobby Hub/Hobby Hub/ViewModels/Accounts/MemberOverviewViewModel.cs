using Hobby_Hub.ViewModels.Catalog;

namespace Hobby_Hub.ViewModels.Accounts;

public record MemberOverviewViewModel(string Name, string Email) : MemberIdentityViewModel(Name, Email)
{
    public bool HasProfilePhoto { get; init; }
    public string? PhoneNumber { get; init; }
    public List<MemberHobbyViewModel> Hobbies { get; init; } = [];
    public List<MemberEnrollmentViewModel> Enrollments { get; init; } = [];
    public int CommunityCount { get; init; }
    public int GoalCount { get; init; }
    // The newest first
    public List<MemberGoalViewModel> Goals { get; init; } = [];
    // Everything the member can book now
    public List<ActivityCardViewModel> OpenActivities { get; init; } = [];
    public List<MemberCommunityPostViewModel> CommunityPosts { get; init; } = [];

    // What one saved hobby has now. The dashboard and the profile open it as a ticket.
    public HobbyTicketViewModel Ticket(MemberHobbyViewModel hobby) => new(hobby,
        Enrollments.Where(booking => booking.HobbySlug == hobby.Slug && !booking.IsCompleted)
            .OrderBy(booking => booking.NextStartsAt ?? DateTime.MaxValue).FirstOrDefault(),
        OpenActivities.Where(activity => activity.HobbyId == hobby.Slug && Enrollments.All(booking => booking.ActivityId != activity.Id))
            .OrderBy(activity => activity.NextStartsAt ?? DateTime.MaxValue).ToList(),
        Goals.FirstOrDefault(goal => goal.HobbySlug == hobby.Slug),
        CommunityPosts.FirstOrDefault(post => post.HobbySlug == hobby.Slug));
}

public record MemberHobbyViewModel(string Name, string Category, string? Icon, DateTime SavedAt,
    string Slug, string CategorySlug, string? CategoryIcon, bool HasCommunity);
public record MemberEnrollmentViewModel(int ActivityId, string Title, string Type, string Delivery, DateTime BookedAt,
    DateTime? EndsAt, long PriceFils, bool IsCompleted, string? VenueAddress, decimal? VenueLatitude, decimal? VenueLongitude,
    DateTime? NextStartsAt, string? Picture, int EnrollmentId, string HobbySlug);
public record MemberGoalViewModel(int GoalId, string HobbySlug, string Title, int StepCount, int CompletedStepCount, string? NextStep);
public record MemberCommunityPostViewModel(int PostId, string Author, string Hobby, string HobbySlug, string Body,
    int ReplyCount, DateTime WrittenAt);
public record HobbyTicketViewModel(MemberHobbyViewModel Hobby, MemberEnrollmentViewModel? Booking,
    List<ActivityCardViewModel> Open, MemberGoalViewModel? Goal, MemberCommunityPostViewModel? Post);
