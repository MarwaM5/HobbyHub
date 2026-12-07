namespace Hobby_Hub.ViewModels.Journey;

public record JourneyGoalCard(int Id, string Hobby, string? Emoji, string Title, short PlannedMinutes,
    int MilestonesDone, int MilestonesTotal)
{
    public int Progress => MilestonesTotal == 0 ? 0 : (int)Math.Round(100.0 * MilestonesDone / MilestonesTotal);
}

public record JourneyGoalDetails(int Id, string Hobby, string Title, string Description, short PlannedMinutes,
    List<JourneyMilestone> Milestones, List<JourneyNote> Notes, List<JourneySession> Sessions,
    JourneySession? ActiveSession);

public record JourneyMilestone(int Id, string Text, bool Done, string? Description);
public record JourneyNote(string Body, DateTime CreatedAt);
public record JourneySession(int Id, string Status, short PlannedMinutes, int ElapsedSeconds);

public record CreateJourneyGoal(string? HobbyId, string? Title, int PlannedMinutes, List<string?>? Milestones);
public record JourneyCompletion(bool Done);
public record JourneyNoteInput(string? Body);
public record JourneyPlanInput(int MilestoneCount, List<JourneyPlanStep>? Steps);
public record JourneyPlanStep(int? Id, string? Text);
public record JourneySessionInput(string? Action, int? SessionId, int Minutes);
