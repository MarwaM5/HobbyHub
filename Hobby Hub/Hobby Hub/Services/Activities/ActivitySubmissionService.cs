using System.Data;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Activities;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Services.Activities;

public class ActivitySubmissionService(ApplicationDbContext database)
{
    public string CoverPath(Guid key) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HobbyHub",
        "activity-covers", $"{key:N}.jpg");

    public async Task<string?> SubmitAsync(ActivitySubmissionForm form, CancellationToken cancellationToken)
    {
        var error = ActivitySubmissionRules.Validate(form);
        if (error is not null) return error;
        var sessions = ActivitySubmissionRules.MakeSessions(form);
        if (sessions.Count == 0) return "Choose valid session dates, days and times.";
        if (form.PublishAt.Year < 2000 || form.BookingClosesAt.Year < 2000)
            return "Choose a display start and booking deadline.";
        var publication = ActivitySubmissionRules.ToUtc(form.PublishAt);
        var deadline = ActivitySubmissionRules.ToUtc(form.BookingClosesAt);
        if (publication >= deadline || deadline > sessions[0].StartsAt)
            return "Set the display start before the booking deadline and the deadline at or before the first session.";

        var cover = form.Cover;
        if (cover is not null && !await IsPreparedCoverAsync(cover, cancellationToken))
            return "Choose a valid JPG, PNG or WebP image up to 5 MB.";

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var hobby = await database.Hobbies.SingleOrDefaultAsync(item => item.Slug == form.HobbyId &&
            item.IsActive && item.Category.IsActive, cancellationToken);
        if (hobby is null) return "Choose an active hobby.";

        var now = DateTime.UtcNow;
        if (ActivityOfferService.HasExpired(publication, now))
            return "Choose a display start after the current time in Amman.";

        var email = form.Email.Trim().ToLowerInvariant();
        var title = form.Title.Trim();
        var alreadySubmitted = await (
            from request in database.ActivityRequests
            join activity in database.Activities on request.ActivityId equals activity.ActivityId
            where request.SubmitterEmail == email && activity.Title == title && activity.HobbyId == hobby.HobbyId &&
                activity.PublishAt == publication && activity.BookingClosesAt == deadline && request.ReviewStatus != "Declined"
            select request.RequestId).AnyAsync(cancellationToken);
        if (alreadySubmitted) return "An activity request with these details has already been submitted.";

        var contact = ActivitySubmissionRules.ContactMethod(form.PreferredContact);
        var organizer = await database.Organizers.SingleOrDefaultAsync(item => item.Email == email, cancellationToken);
        if (organizer is null)
        {
            organizer = new Organizer
            {
                Email = email, BusinessName = form.BusinessName.Trim(), ContactName = form.Name.Trim(),
                Phone = form.Phone, PreferredContact = contact, IsActive = true, CreatedAt = now
            };
            database.Organizers.Add(organizer);
            await database.SaveChangesAsync(cancellationToken);
        }

        var paid = form.PriceJod > 0;
        var rates = await SiteSettingsService.ReadRatesAsync(database, cancellationToken);
        var online = form.Delivery == "online";
        var activityRecord = new Activity
        {
            OrganizerId = organizer.OrganizerId, Title = title, HobbyId = hobby.HobbyId, CategoryId = hobby.CategoryId,
            Description = form.Description.Trim(), LearningOutcomes = form.LearningOutcomes?.Trim(),
            Level = form.Level == "All levels" ? "AllLevels" : form.Level, ActivityType = form.Type, Capacity = form.Seats,
            TicketPriceFils = (long)(form.PriceJod!.Value * 1000), CommissionPercent = paid ? rates.DefaultCommissionPercent : 0,
            Delivery = online ? "Online" : "InPerson", VenueAddress = online ? null : form.Location?.Trim(),
            ZoomLink = online ? form.ZoomUrl : null, ZoomMeetingId = online ? form.ZoomMeetingId : null,
            ZoomPasscode = online ? form.ZoomPasscode : null, IsHomepageFeatured = form.IsFeatured,
            PublishAt = publication, BookingClosesAt = deadline, Status = "Draft", CreatedAt = now
        };
        database.Activities.Add(activityRecord);
        await database.SaveChangesAsync(cancellationToken);

        foreach (var session in sessions) session.ActivityId = activityRecord.ActivityId;
        database.ActivitySessions.AddRange(sessions);
        database.ActivityRequests.Add(new ActivityRequest
        {
            ActivityId = activityRecord.ActivityId, SubmitterName = form.Name.Trim(), SubmitterEmail = email,
            SubmitterPhone = form.Phone, SubmittedBusinessName = form.BusinessName.Trim(), PreferredContact = contact,
            Message = form.Message?.Trim(), PayoutAccountName = paid ? form.PayoutName?.Trim() : null,
            PayoutMethod = paid ? ActivitySubmissionRules.PayoutMethod(form.PayoutMethod) : null,
            PayoutProvider = paid ? form.PayoutProvider?.Trim() : null, PayoutAccountNumber = paid ? form.PayoutIdentifier?.Trim() : null,
            AcceptedTermsAt = now, SubmittedAt = now, ReviewStatus = "Review"
        });

        string? path = null;
        try
        {
            if (cover is not null)
            {
                var key = Guid.NewGuid();
                path = CoverPath(key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await using var stream = File.Create(path);
                await cover.CopyToAsync(stream, cancellationToken);
                activityRecord.CoverImage = $"/activity-covers/{key:N}";
            }
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }
        catch
        {
            if (path is not null) File.Delete(path);
            throw;
        }
    }

    private static async Task<bool> IsPreparedCoverAsync(IFormFile cover, CancellationToken cancellationToken)
    {
        if (cover.Length is < 4 or > 5 * 1024 * 1024 || cover.ContentType != "image/jpeg") return false;
        await using var stream = cover.OpenReadStream();
        var signature = new byte[3];
        await stream.ReadExactlyAsync(signature, cancellationToken);
        return signature[0] == 0xff && signature[1] == 0xd8 && signature[2] == 0xff;
    }
}
