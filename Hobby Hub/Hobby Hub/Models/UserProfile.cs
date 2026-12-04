namespace Hobby_Hub.Models
{
    public class UserProfile
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? ProfileImage { get; set; }
        public DateTime CreatedAt { get; set; }
        public string IdentityUserId { get; set; } = string.Empty;
        public ApplicationUser IdentityUser { get; set; } = null!;
    }
}
