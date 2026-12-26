namespace Hobby_Hub.Models;

public class CommunityReplyReaction
{
    public int ReplyId { get; set; }
    public int UserId { get; set; }
    public string Kind { get; set; } = "Helpful";
    public DateTime CreatedAt { get; set; }
}
