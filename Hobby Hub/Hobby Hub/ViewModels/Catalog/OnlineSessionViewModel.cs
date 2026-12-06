namespace Hobby_Hub.ViewModels.Catalog;

public record OnlineSessionViewModel(int Id, string Title, string Type, string Organizer,
    string? ZoomUrl, string? ZoomMeetingId, string? ZoomPasscode, List<ActivitySessionViewModel> Sessions)
{
    public string JoinState { get; init; } = "unscheduled";
    public DateTime? NextSessionStartsAt { get; init; }
    public long? RefreshAfterMilliseconds { get; init; }
}
