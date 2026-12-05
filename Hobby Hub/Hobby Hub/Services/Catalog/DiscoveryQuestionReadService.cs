using Hobby_Hub.Data;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Catalog;

public class DiscoveryQuestionReadService(ApplicationDbContext database)
{
    public async Task<List<DiscoveryQuestionViewModel>> GetActiveQuestionsAsync(CancellationToken cancellationToken)
    {
        var questions = await database.DiscoveryQuestions.AsNoTracking()
            .Where(question => question.IsActive)
            .OrderBy(question => question.SortOrder).ThenBy(question => question.QuestionId)
            .Select(question => new DiscoveryQuestionViewModel(question.QuestionCode, question.Prompt,
                question.QuestionType, question.QuestionRole, question.IsRequired,
                database.DiscoveryOptions.Where(option => option.QuestionId == question.QuestionId)
                    .OrderBy(option => option.SortOrder).ThenBy(option => option.OptionId)
                    .Select(option => new DiscoveryOptionViewModel(
                        option.OptionCode, option.Label, option.IsExclusive, option.Meaning,
                        (from mapping in database.DiscoveryOptionHobbies
                         join hobby in database.Hobbies on mapping.HobbyId equals hobby.HobbyId
                         where mapping.OptionId == option.OptionId && hobby.IsActive && hobby.Category.IsActive
                         orderby hobby.Slug select hobby.Slug).ToList())).ToList()))
            .ToListAsync(cancellationToken);

        return questions.Select(question =>
        {
            if (question.Role != "Interest" || question.Type == "Rating") return question;
            var options = question.Options.Where(option =>
                option.Meaning != "Positive" || option.HobbyIds.Count > 0).ToList();
            return question with { Options = options };
        }).Where(question => question.Role != "Interest" || question.Type == "Rating" ||
            question.Options.Any(option => option.Meaning == "Positive")).ToList();
    }
}
