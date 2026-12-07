namespace Hobby_Hub.ViewModels.Journey;

public record JourneyIdeaInput(string? HobbyId, string? Level, int PlannedMinutes, string? Tools, Guid? PreviousIdea);
public record JourneyIdea(string? Title, string? Description, string? Place, List<JourneyIdeaStep>? Steps);
public record JourneyIdeaStep(string? Title, string? Instruction, int Minutes);
public record JourneyIdeaSave(Guid IdeaId);
