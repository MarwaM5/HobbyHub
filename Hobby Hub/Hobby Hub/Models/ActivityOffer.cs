namespace Hobby_Hub.Models
{
    public class ActivityOffer
    {
        public int OfferId { get; set; }
        public int RequestId { get; set; }
        public int VersionNumber { get; set; }
        public int PreparedByUserId { get; set; }
        public DateTime PreparedAt { get; set; }
        public DateTime? SentAt { get; set; }
        public DateTime PublishAt { get; set; }
        public DateTime BookingClosesAt { get; set; }
        public bool IsHomepageFeatured { get; set; }
        public long TicketPriceFils { get; set; }
        public decimal CommissionPercent { get; set; }
        public long ListingFeeFils { get; set; }
        public long HomepageFeeFils { get; set; }
        public string? ReceivingAccountName { get; set; }
        public string? ReceivingMethod { get; set; }
        public string? ReceivingProvider { get; set; }
        public string? ReceivingAccountNumber { get; set; }
        public string? ReplyDecision { get; set; }
        public string? ReplyChannel { get; set; }
        public string? ReplyReference { get; set; }
        public DateTime? RepliedAt { get; set; }
    }
}
