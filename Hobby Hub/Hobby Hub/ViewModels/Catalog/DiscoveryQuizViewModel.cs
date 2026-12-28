namespace Hobby_Hub.ViewModels.Catalog;

public record DiscoveryQuizViewModel(
    List<DiscoveryHobbyViewModel> Hobbies, List<DiscoveryQuestionViewModel> Questions,
    DiscoveryAttemptViewModel? Attempt, List<string> SavedHobbyIds, string BankVersion,
    List<ActivityCardViewModel> Activities);

public record DiscoveryQuestionViewModel(string Id, string Prompt, string Type, string Role,
    bool Required, List<DiscoveryOptionViewModel> Options);

public record DiscoveryOptionViewModel(string Id, string Label, bool IsExclusive, string Meaning, List<string> HobbyIds);
