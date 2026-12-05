namespace Hobby_Hub.ViewModels.Catalog;

public record CatalogCategoryViewModel(
    string Id, string Name, string? Emoji, string TintColor, List<CatalogHobbyViewModel> Hobbies);

public record CatalogHobbyViewModel(string Id, string Name, string? Emoji, string Definition);
