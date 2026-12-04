namespace Hobby_Hub.Models
{
    public class DiscoveryQuestion
    {
        public int QuestionId { get; set; }
        public string QuestionCode { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public string QuestionType { get; set; } = string.Empty;
        public string QuestionRole { get; set; } = string.Empty;
        public bool IsRequired { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }
}
