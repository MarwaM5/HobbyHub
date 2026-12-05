using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Discovery;

public class DiscoverySavedHobbies(ApplicationDbContext database)
{
    public Task<List<string>> GetSavedSlugsAsync(string accountId, CancellationToken cancellationToken)
        => (from saved in database.SavedHobbies.AsNoTracking()
            join profile in database.UserProfiles on saved.UserId equals profile.UserId
            join hobby in database.Hobbies on saved.HobbyId equals hobby.HobbyId
            where profile.IdentityUserId == accountId
            select hobby.Slug).ToListAsync(cancellationToken);

    public async Task<bool> SetSavedAsync(string accountId, string slug, bool saved, CancellationToken cancellationToken)
    {
        var userId = await database.UserProfiles.Where(profile => profile.IdentityUserId == accountId)
            .Select(profile => (int?)profile.UserId).SingleOrDefaultAsync(cancellationToken);
        var hobbyId = await database.Hobbies.Where(hobby => hobby.Slug == slug &&
                (!saved || (hobby.IsActive && hobby.Category.IsActive)))
            .Select(hobby => (int?)hobby.HobbyId).SingleOrDefaultAsync(cancellationToken);
        if (userId is null || hobbyId is null) return false;

        var match = database.SavedHobbies.Where(item => item.UserId == userId && item.HobbyId == hobbyId);
        if (!saved)
        {
            await match.ExecuteDeleteAsync(cancellationToken);
            return true;
        }

        if (await match.AnyAsync(cancellationToken)) return true;
        var record = new SavedHobby { UserId = userId.Value, HobbyId = hobbyId.Value };
        database.SavedHobbies.Add(record);
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            database.Entry(record).State = EntityState.Detached;
            if (!await match.AnyAsync(cancellationToken)) throw;
        }

        return true;
    }
}
