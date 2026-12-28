namespace Hobby_Hub.ViewModels.Catalog;

public record ActivityBrowseViewModel(List<ActivityCardViewModel> Activities, List<CatalogCategoryViewModel> Categories);

public record ActivityCardViewModel(int Id, string Title, string Type, string Description, string HobbyId,
    string HobbyName, string CategoryId, string CategoryName, string? ImageUrl, string Organizer, string Level,
    string Delivery, decimal PriceJod, int Seats, int SessionCount, DateTime? NextStartsAt, string? Venue);
