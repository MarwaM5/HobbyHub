using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;

namespace Hobby_Hub.Areas.Admin.ViewModels;

// Organizers = active organizers. NewMessages = contact messages nobody opened yet.
public record AdminDashboard(IReadOnlyList<WorkspaceActivityRow> Activities, WorkspaceStatistics Statistics,
    DashboardSettlementTotals Settlements, int Organizers, int NewMessages);

public record AdminRequestsPage(IReadOnlyList<WorkspaceActivityRow> Requests, string Filter)
{
    // Live activities have their own page.
    public static bool Matches(WorkspaceActivityRow row, string filter) => !row.IsLive && filter switch
    {
        "you" => row.NeedsAdmin,
        "wait" => row.NeedsOrganizer,
        "declined" => row.Stage is null,
        _ => true
    };
}

public record AdminActivitiesPage(IReadOnlyList<WorkspaceActivityRow> Activities, string Filter, string Type)
{
    public static bool Matches(WorkspaceActivityRow row, string filter, string type) =>
        row.IsLive && (type == "all" || row.Type == type) && filter switch
    {
        "open" => !row.IsFinished,
        "finished" => row.IsFinished,
        _ => true
    };
}

// PreviewTime is null when the demo clock is not available (everywhere except this computer in Development).
public record AdminProfilePage(string Name, string Email, DateTime? PreviewTime, bool IsPreviewing);
