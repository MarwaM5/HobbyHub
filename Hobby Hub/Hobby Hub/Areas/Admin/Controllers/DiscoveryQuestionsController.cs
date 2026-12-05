using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[Route("admin/catalog/questions")]
public class DiscoveryQuestionsController(ApplicationDbContext database, DiscoveryQuestionReadService reader) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var questions = await database.DiscoveryQuestions.AsNoTracking().Where(question => question.IsActive)
            .OrderByDescending(question => question.QuestionRole).ThenBy(question => question.SortOrder).ThenBy(question => question.QuestionId)
            .Select(question => new
            {
                id = question.QuestionId,
                question.Prompt,
                role = question.QuestionRole,
                options = database.DiscoveryOptions.Where(option => option.QuestionId == question.QuestionId)
                    .OrderBy(option => option.SortOrder).ThenBy(option => option.OptionId)
                    .Select(option => new
                    {
                        id = option.OptionId,
                        option.Label,
                        option.Meaning,
                        hobbyIds = database.DiscoveryOptionHobbies.Where(link => link.OptionId == option.OptionId)
                            .Select(link => link.HobbyId).ToList()
                    }).ToList()
            }).ToListAsync(cancellationToken);
        var hobbies = await database.Hobbies.AsNoTracking()
            .Where(hobby => hobby.IsActive && hobby.Category.IsActive).OrderBy(hobby => hobby.Name)
            .Select(hobby => new { id = hobby.HobbyId, hobby.Name }).ToListAsync(cancellationToken);
        var preview = await reader.GetActiveQuestionsAsync(cancellationToken);
        return Json(new { questions, hobbies, preview });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(DiscoveryQuestionForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(form.Prompt) || form.Prompt.Trim().Length > 1000)
            return Invalid("Enter a question of up to 1,000 characters.");

        await using var transaction = await database.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var question = await database.DiscoveryQuestions.SingleOrDefaultAsync(
            item => item.QuestionId == form.Id && item.IsActive, cancellationToken);
        if (form.Id != 0 && question is null) return NotFound();

        var options = await database.DiscoveryOptions.Where(option => option.QuestionId == form.Id)
            .OrderBy(option => option.SortOrder).ThenBy(option => option.OptionId).ToListAsync(cancellationToken);
        if (question is null)
        {
            options =
            [
                new() { OptionCode = "yes", Meaning = "Positive", SortOrder = 1 },
                new() { OptionCode = "no", Meaning = "Negative", SortOrder = 2 },
                new() { OptionCode = "unsure", Meaning = "Unknown", SortOrder = 3 }
            ];
        }
        var labels = form.Labels.Select(label => label?.Trim() ?? "").ToList();
        if (labels.Count != options.Count || labels.Any(label => label.Length is 0 or > 300) ||
            labels.Distinct(StringComparer.OrdinalIgnoreCase).Count() != labels.Count)
            return Invalid("Enter a different answer of up to 300 characters for each option.");

        var activeHobbyIds = await database.Hobbies.Where(hobby => hobby.IsActive && hobby.Category.IsActive)
            .Select(hobby => hobby.HobbyId).ToListAsync(cancellationToken);
        var optionIds = options.Select(option => option.OptionId).ToList();
        var previousLinks = await database.DiscoveryOptionHobbies.Where(link => optionIds.Contains(link.OptionId))
            .ToListAsync(cancellationToken);
        var existingHobbyIds = previousLinks.Select(link => link.HobbyId);
        if (form.Options.Keys.Any(index => index < 0 || index >= options.Count || options[index].Meaning != "Positive") ||
            form.Options.Values.SelectMany(ids => ids).Except(activeHobbyIds).Any())
            return Invalid("Choose active hobbies for the interest answers.");

        var interest = question is null || question.QuestionRole == "Interest";
        if (interest)
        {
            for (var index = 0; index < options.Count; index++)
            {
                if (options[index].Meaning == "Positive" &&
                    !form.Options.ContainsKey(index) &&
                    !previousLinks.Any(link => link.OptionId == options[index].OptionId && !activeHobbyIds.Contains(link.HobbyId)))
                    return Invalid("Link at least one hobby to each positive answer.");
            }

            var removedHobbyIds = existingHobbyIds.Intersect(activeHobbyIds)
                .Except(form.Options.Values.SelectMany(ids => ids)).ToList();
            var coveredElsewhere = await LinkedActiveHobbies(form.Id).ToListAsync(cancellationToken);
            if (removedHobbyIds.Except(coveredElsewhere).Any())
                return Invalid("Link each removed hobby to another active question before removing its last link.");
        }

        if (question is null)
        {
            var nextOrder = await database.DiscoveryQuestions.Where(item => item.QuestionRole == "Interest")
                .MaxAsync(item => (int?)item.SortOrder, cancellationToken) ?? 0;
            question = new DiscoveryQuestion
            {
                QuestionCode = $"I-{Guid.NewGuid():N}", QuestionType = "Single", QuestionRole = "Interest",
                IsActive = true, IsRequired = true, SortOrder = nextOrder + 1
            };
            database.Add(question);
            await database.SaveChangesAsync(cancellationToken);
            foreach (var option in options) option.QuestionId = question.QuestionId;
            database.AddRange(options);
            await database.SaveChangesAsync(cancellationToken);
        }

        for (var index = 0; index < options.Count; index++)
        {
            var option = options[index];
            option.Label = labels[index];
            if (!interest || option.Meaning != "Positive") continue;

            var selected = form.Options.GetValueOrDefault(index) ?? [];
            var links = previousLinks.Where(link => link.OptionId == option.OptionId).ToList();
            database.RemoveRange(links.Where(link => activeHobbyIds.Contains(link.HobbyId) && !selected.Contains(link.HobbyId)));
            foreach (var hobbyId in selected.Distinct().Except(links.Select(link => link.HobbyId)))
                database.Add(new DiscoveryOptionHobby { OptionId = option.OptionId, HobbyId = hobbyId });
        }
        question.Prompt = form.Prompt.Trim();
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("archive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var question = await ActiveInterestQuestions().SingleOrDefaultAsync(item => item.QuestionId == id, cancellationToken);
        if (question is null) return NotFound();
        var linked = from option in database.DiscoveryOptions
                     join link in database.DiscoveryOptionHobbies on option.OptionId equals link.OptionId
                     join hobby in database.Hobbies on link.HobbyId equals hobby.HobbyId
                     where option.QuestionId == id && hobby.IsActive && hobby.Category.IsActive
                     select hobby.HobbyId;
        if (await linked.Except(LinkedActiveHobbies(id)).AnyAsync(cancellationToken))
            return Invalid("Link these hobbies to another active question before deleting this question.");

        question.IsActive = false;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("move")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, int direction, CancellationToken cancellationToken)
    {
        if (direction is not (-1 or 1)) return Invalid("Choose a valid direction.");
        await using var transaction = await database.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var questions = await ActiveInterestQuestions().OrderBy(item => item.SortOrder)
            .ThenBy(item => item.QuestionId).ToListAsync(cancellationToken);
        var index = questions.FindIndex(item => item.QuestionId == id);
        if (index < 0) return NotFound();
        var otherIndex = index + direction;
        if (otherIndex < 0 || otherIndex >= questions.Count) return Ok();

        (questions[index], questions[otherIndex]) = (questions[otherIndex], questions[index]);
        for (var position = 0; position < questions.Count; position++) questions[position].SortOrder = position + 1;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok();
    }

    private IQueryable<DiscoveryQuestion> ActiveInterestQuestions() =>
        database.DiscoveryQuestions.Where(question => question.IsActive && question.QuestionRole == "Interest");

    private IQueryable<int> LinkedActiveHobbies(int exceptQuestionId) =>
        from question in ActiveInterestQuestions()
        join option in database.DiscoveryOptions on question.QuestionId equals option.QuestionId
        join link in database.DiscoveryOptionHobbies on option.OptionId equals link.OptionId
        where question.QuestionId != exceptQuestionId && option.Meaning == "Positive"
        select link.HobbyId;

    private BadRequestObjectResult Invalid(string message) => BadRequest(new { message });
}
