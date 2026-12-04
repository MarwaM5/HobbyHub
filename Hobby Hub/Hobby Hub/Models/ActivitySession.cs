namespace Hobby_Hub.Models
{
    public class ActivitySession
    {
        public int ActivitySessionId { get; set; }
        public int ActivityId { get; set; }
        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
    }
}
