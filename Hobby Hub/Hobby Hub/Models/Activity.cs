namespace Hobby_Hub.Models
{
    public class Activity
    {
        public int ActivityId { get; set; }
        public int? OrganizerId { get; set; }
        public int HobbyId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? LearningOutcomes { get; set; }
        public string Level { get; set; } = string.Empty;
        public string ActivityType { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public long TicketPriceFils { get; set; }
        public decimal CommissionPercent { get; set; }
        public string Delivery { get; set; } = string.Empty;
        public string? VenueAddress { get; set; }
        // The pin on the map. Older activities and online activities have none.
        public decimal? VenueLatitude { get; set; }
        public decimal? VenueLongitude { get; set; }
        public string? ZoomLink { get; set; }
        public string? ZoomMeetingId { get; set; }
        public string? ZoomPasscode { get; set; }
        public string? CoverImage { get; set; }
        public DateTime PublishAt { get; set; }
        public DateTime BookingClosesAt { get; set; }
        public bool IsHomepageFeatured { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int CategoryId { get; set; }
    }
}
