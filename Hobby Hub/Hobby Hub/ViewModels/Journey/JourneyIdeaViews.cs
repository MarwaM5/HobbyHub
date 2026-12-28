namespace Hobby_Hub.ViewModels.Journey;

public record JourneyIdeaInput(string? HobbyId, string? Level, int PlannedMinutes, string? Tools, Guid? PreviousIdea,
    string? Language = null);
// Tools are the member's own words. They are part of the idea so that they are translated with it.
public record JourneyIdea(string? Title, string? Description, string? Place, List<JourneyIdeaStep>? Steps, string? Tools = null);
public record JourneyIdeaStep(string? Title, string? Instruction, int Minutes);
public record JourneyIdeaSave(Guid IdeaId, string? Language = null);
public record JourneyIdeaTranslation(Guid IdeaId, string? Language);
