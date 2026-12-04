namespace Hobby_Hub.Models
{
    public class ContactMessage
    {
        public int MessageId { get; set; }
        public int? UserId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string SubjectOrTopic { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
    }
}
