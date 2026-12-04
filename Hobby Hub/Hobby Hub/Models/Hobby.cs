namespace Hobby_Hub.Models
{
    public class Hobby
    {
        public int HobbyId { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;
        public string Slug { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;
        public string StarterStep { get; set; } = string.Empty;
        public string StartingRequirements { get; set; } = string.Empty;
        public string? IconKey { get; set; }
        public bool CanStartAtHome { get; set; }
        public bool NeedsOtherPeople { get; set; }
        public bool IsCompetitive { get; set; }
        public bool NeedsLongFirstSession { get; set; }
        public bool SupportsRegularPractice { get; set; }
        public bool SupportsOccasionalPractice { get; set; }
        public bool SupportsOutingPractice { get; set; }
        public bool IsActive { get; set; }
        public string? HomeImagePath { get; set; }
    }
}
