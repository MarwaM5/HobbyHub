namespace Hobby_Hub.Models
{
    public class Organizer
    {
        public int OrganizerId { get; set; }
        public string? IdentityUserId { get; set; }
        public string BusinessName { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string PreferredContact { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? PayoutAccountName { get; set; }
        public string? PayoutMethod { get; set; }
        public string? PayoutProvider { get; set; }
        public string? PayoutAccountNumber { get; set; }
    }
}
