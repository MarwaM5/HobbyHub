namespace Hobby_Hub.Models
{
    public class ContentBlock
    {
        public int ContentBlockId { get; set; }
        public string BlockKey { get; set; } = string.Empty;
        public string PageKey { get; set; } = string.Empty;
        public string BlockType { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? BodyText { get; set; }
        public string? ImagePath { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int? UpdatedByUserId { get; set; }
    }
}
