using Hobby_Hub.ViewModels.Catalog;
using Hobby_Hub.ViewModels.Communities;

namespace Hobby_Hub.ViewModels.Accounts;

// Everything a member can do with one hobby. Community and Goal are null when there is none.
public record MemberHobbyPageViewModel(string Slug, string Name, string Category, string CategorySlug, string? CategoryIcon,
    string Definition, string StarterStep, string StartingRequirements)
{
    public List<ActivityCardViewModel> Activities { get; init; } = [];
    // Classes of the same category. The page shows them only when this hobby has none.
    public List<ActivityCardViewModel> Similar { get; init; } = [];
    public CommunityCard? Community { get; init; }
    public MemberHobbyGoalViewModel? Goal { get; init; }
}

public record MemberHobbyGoalViewModel(int GoalId, string Title);
