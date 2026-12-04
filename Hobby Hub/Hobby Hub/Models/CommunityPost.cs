namespace Hobby_Hub.Models
{
    public class CommunityPost
    {
        public int PostId { get; set; }
        public int CommunityId { get; set; }
        public int AuthorUserId { get; set; }
        public string Body { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
