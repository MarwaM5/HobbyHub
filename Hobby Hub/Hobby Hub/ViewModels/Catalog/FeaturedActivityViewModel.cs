namespace Hobby_Hub.ViewModels.Catalog;

public record FeaturedActivityViewModel(int Id, string Title, string Type, decimal PriceJod, string? ImageUrl,
    DateTime? NextStartsAt, int Seats);

public record HomeCatalogViewModel(List<CatalogCategoryViewModel> Categories, List<FeaturedActivityViewModel> Featured);

public record ActivityDetailsViewModel(int Id, string Title, string Type, decimal PriceJod, string? ImageUrl,
    string HobbyId, string HobbyName, string CategoryId, string CategoryName, string? Emoji, string Organizer, string Level,
    string Delivery, string? Location, string Description, string? WhatYouLearn, int Seats,
    List<ActivitySessionViewModel> ScheduledSessions, bool IsEnrolled, decimal? Latitude, decimal? Longitude);

public record ActivitySessionViewModel(DateTime StartsAt, DateTime EndsAt);
