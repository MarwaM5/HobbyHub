namespace Hobby_Hub.Models
{
    // What HobbyHub tells an organizer. It stays on the site even when the email is not delivered.
    public class OrganizerUpdate
    {
        public const string Message = "Message";
        public const string Answer = "Answer";
        public const string Closed = "Closed";

        public int UpdateId { get; set; }
        public int OrganizerId { get; set; }
        public int? RequestId { get; set; }
        public int? ContactMessageId { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        // The window on the site makes one ID, so sending the same window twice saves one update.
        public Guid SubmissionId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
