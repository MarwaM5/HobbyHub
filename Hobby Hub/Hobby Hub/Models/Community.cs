namespace Hobby_Hub.Models
{
    public class Community
    {
        public int CommunityId { get; set; }
        public int HobbyId { get; set; }
        public Hobby Hobby { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
