namespace Hobby_Hub.Models
{
    public class OrganizerPayout
    {
        public int PayoutId { get; set; }
        public int ActivityId { get; set; }
        public string RecipientName { get; set; } = string.Empty;
        public string TransferMethod { get; set; } = string.Empty;
        public string ReceivingProvider { get; set; } = string.Empty;
        public string RecipientAccountNumber { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public long AmountFils { get; set; }
        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public string? Notes { get; set; }
    }
}
