using Hobby_Hub.Models;
using Hobby_Hub.ViewModels.Journey;

namespace Hobby_Hub.Services.Journey;

public static class PracticeSessionTiming
{
    public static bool ValidDuration(int minutes) => minutes is >= 5 and <= 480;

    public static JourneySession Snapshot(PracticeSession session, DateTime now)
    {
        var elapsed = session.PracticedSeconds;
        var status = session.Status;
        if (status == "Running" && session.LastResumedAt is { } resumed)
        {
            var available = Math.Max(0, session.PlannedMinutes * 60 - elapsed);
            elapsed += (int)Math.Clamp((now - resumed).TotalSeconds, 0, available);
            if (elapsed >= session.PlannedMinutes * 60) status = "Expired";
        }
        return new JourneySession(session.SessionId, status, session.PlannedMinutes, elapsed);
    }

    public static string? Apply(PracticeSession session, string? action, int minutes, DateTime now)
    {
        var state = Snapshot(session, now);
        if (action == "extend" && (minutes is < 5 or > 180 || state.PlannedMinutes + minutes > 480))
            return "Add 5–180 whole minutes, up to 480 minutes in one session.";

        session.PracticedSeconds = state.ElapsedSeconds;
        session.Status = state.Status;
        session.LastResumedAt = null;
        switch (action)
        {
            case "pause" when state.Status is "Running" or "Paused" or "Expired":
                if (state.Status == "Running") session.Status = "Paused";
                break;
            case "resume" when state.Status == "Paused":
                session.Status = "Running";
                break;
            case "extend" when state.Status is "Running" or "Paused" or "Expired":
                session.PlannedMinutes += (short)minutes;
                if (state.Status == "Expired") session.Status = "Running";
                break;
            case "end" when state.Status is "Running" or "Paused" or "Expired":
                session.Status = "Ended";
                session.EndedAt = now;
                break;
            default:
                return "This session has changed. Refresh the page and try again.";
        }
        if (session.Status == "Running") session.LastResumedAt = now;
        return null;
    }
}
