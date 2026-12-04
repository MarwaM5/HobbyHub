namespace Hobby_Hub.Models
{
    public class GoalMilestone
    {
        public int MilestoneId { get; set; }
        public int GoalId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int SortOrder { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
