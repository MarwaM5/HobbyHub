namespace Hobby_Hub.Models
{
    public class Invoice
    {
        public int InvoiceId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public long ListingChargeFils { get; set; }
        public long HomepageChargeFils { get; set; }
        public DateTime IssuedAt { get; set; }
        public DateTime? DueAt { get; set; }
        public int CreatedByUserId { get; set; }
        public int OfferId { get; set; }
    }
}
