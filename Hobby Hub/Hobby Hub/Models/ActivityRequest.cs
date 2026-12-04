namespace Hobby_Hub.Models
{
    public class ActivityRequest
    {
        public int RequestId { get; set; }
        public int ActivityId { get; set; }
        public string SubmitterName { get; set; } = string.Empty;
        public string SubmitterEmail { get; set; } = string.Empty;
        public string SubmitterPhone { get; set; } = string.Empty;
        public string SubmittedBusinessName { get; set; } = string.Empty;
        public string PreferredContact { get; set; } = string.Empty;
        public string? Message { get; set; }
        public string? PayoutAccountName { get; set; }
        public string? PayoutMethod { get; set; }
        public string? PayoutProvider { get; set; }
        public string? PayoutAccountNumber { get; set; }
        public DateTime AcceptedTermsAt { get; set; }
        public string ReviewStatus { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
    }
}
