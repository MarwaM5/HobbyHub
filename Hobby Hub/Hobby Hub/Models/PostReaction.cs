namespace Hobby_Hub.Models
{
    public class PostReaction
    {
        public int PostId { get; set; }
        public int UserId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
