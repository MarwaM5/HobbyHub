namespace Hobby_Hub.Models
{
    public class PaymentTransaction
    {
        public int TransactionId { get; set; }
        public string Purpose { get; set; } = string.Empty;
        public int? EnrollmentId { get; set; }
        public int? InvoiceId { get; set; }
        public int? PayoutId { get; set; }
        public string Method { get; set; } = string.Empty;
        public long AmountFils { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentRequestKey { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public string? TransferReference { get; set; }
        public string? PaymentProvider { get; set; }
        public string? FailureReason { get; set; }
        public string ExecutionMode { get; set; } = string.Empty;
        public string? ProviderMessageId { get; set; }
        public string? ProviderInstructionId { get; set; }
    }
}
