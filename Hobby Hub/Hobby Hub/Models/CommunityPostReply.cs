namespace Hobby_Hub.Models
{
    public class CommunityPostReply
    {
        public int ReplyId { get; set; }
        public int PostId { get; set; }
        public int AuthorUserId { get; set; }
        public string Body { get; set; } = string.Empty;
        // File name in the CommunityPhotos folder, or null when there is no photo.
        public string? ImageFile { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
