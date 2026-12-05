namespace Hobby_Hub.ViewModels.Catalog;

public record DiscoveryHobbyViewModel(string Id, string Name, string CategoryId, string? Emoji,
    string Definition, string Starter, string Needs, string? CategoryName = null);
