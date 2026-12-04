namespace Hobby_Hub.Models
{
    public class DiscoveryOption
    {
        public int OptionId { get; set; }
        public int QuestionId { get; set; }
        public string OptionCode { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public bool IsExclusive { get; set; }
        public int SortOrder { get; set; }
        public string Meaning { get; set; } = string.Empty;
    }
}
