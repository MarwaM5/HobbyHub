namespace Hobby_Hub.Models
{
    public class GoalNote
    {
        public int NoteId { get; set; }
        public int GoalId { get; set; }
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
