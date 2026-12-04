namespace Hobby_Hub.Models
{
    public class CommunityMembership
    {
        public int UserId { get; set; }
        public int CommunityId { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
