namespace Hobby_Hub.Models
{
    public class SavedHobby
    {
        public int UserId { get; set; }
        public int HobbyId { get; set; }
        public DateTime SavedAt { get; set; }
    }
}
