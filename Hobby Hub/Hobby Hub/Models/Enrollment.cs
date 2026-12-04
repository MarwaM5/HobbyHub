namespace Hobby_Hub.Models
{
    public class Enrollment
    {
        public int EnrollmentId { get; set; }
        public int UserId { get; set; }
        public int ActivityId { get; set; }
        public string Status { get; set; } = string.Empty;
        public long BookedPriceFils { get; set; }
        public decimal BookedCommissionPercent { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? HoldExpiresAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }
}
