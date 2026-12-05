using Hobby_Hub.ViewModels.Catalog;

namespace Hobby_Hub.Services.Discovery;

public static class DiscoveryAnswerReader
{
    public static List<DiscoveryAiAnswer> Read(
        DiscoveryAttemptViewModel attempt, IReadOnlyList<DiscoveryQuestionViewModel> questions)
    {
        var result = new List<DiscoveryAiAnswer>();
        foreach (var question in questions)
        {
            if (!attempt.Answers.TryGetValue(question.Id, out var selected))
                continue;

            var displayedHobbies = question.Options.SelectMany(option => option.HobbyIds).Distinct().ToList();
            var choices = question.Options.Where(option => selected.Contains(option.Id))
                .Select(option => new DiscoveryAiChoice(option.Id, option.Label, option.Meaning,
                    option.Meaning == "Negative" ? displayedHobbies : option.HobbyIds)).ToList();
            result.Add(new DiscoveryAiAnswer(question.Id, question.Prompt, choices));
        }

        return result;
    }
}
