namespace Hobby_Hub.Areas.Admin.ViewModels;

public class DiscoveryQuestionForm
{
    public int Id { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public List<string> Labels { get; set; } = [];
    public Dictionary<int, List<int>> Options { get; set; } = [];
}
