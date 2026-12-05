using Hobby_Hub.ViewModels.Catalog;

namespace Hobby_Hub.Services.Catalog;

public static class DiscoveryAnswerValidator
{
    public static bool IsValid(DiscoveryAttemptViewModel attempt, List<DiscoveryQuestionViewModel> questions)
    {
        if (attempt.Answers is null || attempt.Step < 0 || attempt.Step > questions.Count)
        {
            return false;
        }

        var questionsById = questions.ToDictionary(question => question.Id);
        foreach (var (questionId, values) in attempt.Answers)
        {
            if (!questionsById.TryGetValue(questionId, out var question) || values is null ||
                values.Length == 0 || values.Distinct().Count() != values.Length)
            {
                return false;
            }

            if (!question.Type.Equals("Multi", StringComparison.OrdinalIgnoreCase) && values.Length != 1)
            {
                return false;
            }

            var options = question.Options.Where(option => values.Contains(option.Id)).ToList();
            if (options.Count != values.Length || (values.Length > 1 && options.Any(option => option.IsExclusive)))
            {
                return false;
            }
        }

        return true;
    }
}
