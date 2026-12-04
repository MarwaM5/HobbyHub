namespace Hobby_Hub.Models
{
    public class PracticeSession
    {
        public int SessionId { get; set; }
        public int GoalId { get; set; }
        public short PlannedMinutes { get; set; }
        public int PracticedSeconds { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime? LastResumedAt { get; set; }
        public DateTime? EndedAt { get; set; }
    }
}
