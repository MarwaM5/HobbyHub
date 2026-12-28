using Hobby_Hub.Data;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Communities;
using Hobby_Hub.ViewModels.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Accounts;

// Reads the page of one hobby: how to start, its classes, its community and the member's goal.
public class MemberHobbyService(ApplicationDbContext database, PublishedActivityReadService activities, CommunityService communities)
{
    public async Task<MemberHobbyPageViewModel?> GetAsync(string slug, int memberId, CancellationToken token)
    {
        var hobby = await database.Hobbies.AsNoTracking()
            .Where(item => item.Slug == slug && item.IsActive && item.Category.IsActive)
            .Select(item => new MemberHobbyPageViewModel(item.Slug, item.Name, item.Category.Name, item.Category.Slug,
                item.Category.IconKey, item.Definition, item.StarterStep, item.StartingRequirements))
            .SingleOrDefaultAsync(token);
        if (hobby is null) return null;

        // The same list as the Classes page, without full classes and the ones this member already booked.
        var booked = await database.Enrollments.AsNoTracking()
            .Where(item => item.UserId == memberId && item.Status == "Confirmed")
            .Select(item => item.ActivityId).ToListAsync(token);
        var open = (await activities.GetBrowseAsync(true, token))
            .Where(activity => activity.Seats > 0 && !booked.Contains(activity.Id)).ToList();
        var goal = await database.Goals.AsNoTracking()
            .Where(item => item.UserId == memberId && database.Hobbies.Any(row => row.HobbyId == item.HobbyId && row.Slug == hobby.Slug))
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new MemberHobbyGoalViewModel(item.GoalId, item.Title))
            .FirstOrDefaultAsync(token);

        return hobby with
        {
            Activities = open.Where(activity => activity.HobbyId == hobby.Slug).ToList(),
            Similar = open.Where(activity => activity.HobbyId != hobby.Slug && activity.CategoryId == hobby.CategorySlug)
                .Take(3).ToList(),
            Community = await communities.CardAsync(hobby.Slug, memberId, token),
            Goal = goal
        };
    }
}
