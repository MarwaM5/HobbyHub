using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public static class ActivitySeats
{
    // Call inside a transaction. Free and paid enrollment writers must take the same activity lock.
    public static Task<Activity?> LockAsync(ApplicationDbContext database, int activityId, CancellationToken token) =>
        database.Activities
            .FromSqlInterpolated($"SELECT * FROM dbo.Activities WITH (UPDLOCK, HOLDLOCK) WHERE ActivityId = {activityId}")
            .AsNoTracking().SingleOrDefaultAsync(token);

    public static IQueryable<Enrollment> Reserved(IQueryable<Enrollment> enrollments, DateTime now) =>
        enrollments.Where(enrollment => enrollment.Status == "Confirmed" ||
            enrollment.Status == "PendingPayment" && enrollment.HoldExpiresAt > now);

    public static Task<bool> IsBookableAsync(ApplicationDbContext database, Activity activity, DateTime now,
        CancellationToken token)
    {
        if (activity.Status != "Published" || activity.PublishAt > now || activity.BookingClosesAt <= now)
            return Task.FromResult(false);

        return database.Hobbies.AnyAsync(hobby => hobby.HobbyId == activity.HobbyId && hobby.IsActive &&
            hobby.Category.IsActive && database.Categories.Any(category =>
                category.CategoryId == activity.CategoryId && category.IsActive), token);
    }
}
