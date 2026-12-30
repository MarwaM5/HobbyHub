using System.Security.Claims;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Site;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ActivityRequestsController(ApplicationDbContext database, ActivityOfferService offers,
    ActivityPublicationService publication, ActivityPreviewClock clock, PublicationCheckoutService publicationCheckout,
    PayPalSandboxClient payPal, ContactAnswerService answers) : Controller
{
    [HttpGet("/admin/activities/records")]
    public async Task<IActionResult> Records(bool listed, CancellationToken token)
    {
        var now = clock.UtcNow;
        var activities = await (from activity in database.Activities.AsNoTracking()
            join organizer in database.Organizers on activity.OrganizerId equals organizer.OrganizerId into organizers
            from organizer in organizers.DefaultIfEmpty()
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            join category in database.Categories on activity.CategoryId equals category.CategoryId
            where !listed || activity.Status == "Published" && activity.PublishAt <= now &&
                now < activity.BookingClosesAt && hobby.IsActive && hobby.Category.IsActive && category.IsActive
            orderby activity.CreatedAt descending, activity.ActivityId descending
            select new
            {
                id = activity.ActivityId, activity.Title, type = activity.ActivityType,
                activity.OrganizerId, organizer = organizer == null ? null : organizer.BusinessName,
                hobby = hobby.Name, category = category.Name, activity.Status,
                activity.TicketPriceFils, activity.CommissionPercent, activity.PublishAt, activity.BookingClosesAt,
                firstSession = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                    .Min(session => (DateTime?)session.StartsAt),
                requestId = database.ActivityRequests.Where(request => request.ActivityId == activity.ActivityId)
                    .OrderByDescending(request => request.RequestId).Select(request => (int?)request.RequestId).FirstOrDefault()
            }).ToListAsync(token);
        var organizerRecords = await database.Organizers.AsNoTracking().OrderByDescending(organizer => organizer.OrganizerId)
            .Select(organizer => new
            {
                organizer.OrganizerId, organizer.BusinessName, organizer.ContactName, organizer.IdentityUserId,
                organizer.Email, organizer.Phone, organizer.IsActive,
                Photo = database.UserProfiles.Where(profile => profile.IdentityUserId == organizer.IdentityUserId)
                    .Select(profile => profile.ProfileImage).FirstOrDefault()
            }).ToListAsync(token);
        return Json(new
        {
            activities,
            organizers = organizerRecords.Select(organizer => new
            {
                id = organizer.OrganizerId, name = organizer.BusinessName, organizer.ContactName, organizer.Email,
                organizer.Phone, organizer.IsActive, photo = ProfilePhotoStorage.AdminUrl(organizer.IdentityUserId, organizer.Photo)
            })
        });
    }

    [HttpGet("/admin/activity-requests")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var requests = await (from request in database.ActivityRequests.AsNoTracking()
                              join activity in database.Activities on request.ActivityId equals activity.ActivityId
                              join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                              let offer = database.ActivityOffers.Where(offer => offer.RequestId == request.RequestId)
                                  .OrderByDescending(offer => offer.VersionNumber).FirstOrDefault()
                              orderby request.SubmittedAt descending, request.RequestId descending
                              select new
                              {
                                  id = request.RequestId, activity.Title, hobby = hobby.Slug, request.SubmittedBusinessName,
                                  agreedFeeFils = offer == null ? (long?)null : offer.ListingFeeFils + offer.HomepageFeeFils,
                                 offerExpired = offer != null && offer.PublishAt <= now &&
                                      (request.ReviewStatus == "AwaitingReply" || request.ReviewStatus == "AwaitingFees" ||
                                          request.ReviewStatus == "ReadyToPublish"),
                                  paidWith = (from invoice in database.Invoices
                                      join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                                      where offer != null && invoice.OfferId == offer.OfferId && payment.Status == "Succeeded"
                                      select payment.Method).FirstOrDefault(),
                                  request.SubmitterEmail, request.ReviewStatus
                              }).ToListAsync(cancellationToken);
        return Json(requests);
    }

    [HttpGet("/admin/activity-requests/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var publicationCheckoutEnabled = publicationCheckout.Enabled || payPal.Enabled;
        var displayNow = clock.UtcNow;
        var details = await (from request in database.ActivityRequests.AsNoTracking()
                             join activity in database.Activities on request.ActivityId equals activity.ActivityId
                             join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                             where request.RequestId == id
                             let offer = database.ActivityOffers.Where(offer => offer.RequestId == request.RequestId)
                                 .OrderByDescending(offer => offer.VersionNumber).FirstOrDefault()
                             select new
                             {
                                 request.SubmitterName, request.SubmittedBusinessName, request.SubmitterEmail,
                                 request.SubmitterPhone, request.PreferredContact, request.Message, request.SubmittedAt, request.ReviewStatus,
                                 activity.Title, activity.Description, activity.ActivityType, hobby = hobby.Name,
                                 activity.Level, activity.Capacity, priceJod = activity.TicketPriceFils / 1000m,
                                 activity.Delivery, activity.VenueAddress, activity.VenueLatitude, activity.VenueLongitude,
                                 activity.ZoomLink, activity.ZoomMeetingId,
                                 activity.ZoomPasscode, activity.CoverImage, activity.IsHomepageFeatured,
                                 activity.PublishAt, activity.BookingClosesAt, request.PayoutAccountName,
                                 request.PayoutMethod, request.PayoutProvider, request.PayoutAccountNumber,
                                 offer,
                                 portalOrganizer = database.Organizers.Any(owner => owner.OrganizerId == activity.OrganizerId && owner.IdentityUserId != null),
                                 publicationCheckoutEnabled,
                                 portalPaymentStatus = (from invoice in database.Invoices
                                     join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                                     where offer != null && invoice.OfferId == offer.OfferId && payment.Purpose == "PublicationPayment" &&
                                         payment.ExecutionMode == "Sandbox"
                                     orderby payment.TransactionId descending
                                     select payment.Status).FirstOrDefault(),
                                 portalPaymentMethod = (from invoice in database.Invoices
                                     join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                                     where offer != null && invoice.OfferId == offer.OfferId && payment.Purpose == "PublicationPayment" &&
                                         payment.ExecutionMode == "Sandbox"
                                     orderby payment.TransactionId descending
                                     select payment.Method).FirstOrDefault(),
                                 offerExpired = offer != null && offer.PublishAt <= now &&
                                     (request.ReviewStatus == "AwaitingReply" || request.ReviewStatus == "AwaitingFees" ||
                                         request.ReviewStatus == "ReadyToPublish"),
                                 listingStartPassed = activity.PublishAt <= now,
                                 publicationStarted = activity.PublishAt <= displayNow,
                                 firstSessionPassed = database.ActivitySessions.Any(session =>
                                     session.ActivityId == activity.ActivityId && session.StartsAt <= now),
                                 receipt = (from invoice in database.Invoices
                                            join payment in database.PaymentTransactions on invoice.InvoiceId equals payment.InvoiceId
                                            join offer in database.ActivityOffers on invoice.OfferId equals offer.OfferId
                                            where offer.RequestId == request.RequestId && invoice.Status == "Paid" &&
                                                payment.Purpose == "PublicationPayment" && payment.Status == "Succeeded"
                                            orderby offer.VersionNumber descending
                                            select new
                                            {
                                                invoice.InvoiceNumber, payment.AmountFils, payment.ExecutionMode, payment.Method,
                                                payment.ConfirmedAt, TransferReference = payment.TransferReference ?? payment.ProviderInstructionId
                                            }).FirstOrDefault(),
                                 sessions = database.ActivitySessions.Where(session => session.ActivityId == activity.ActivityId)
                                     .OrderBy(session => session.StartsAt)
                                     .Select(session => new { session.StartsAt, session.EndsAt }).ToList()
                             }).SingleOrDefaultAsync(cancellationToken);
        if (details is null) return NotFound();
        var organizer = await (from request in database.ActivityRequests
            join activity in database.Activities on request.ActivityId equals activity.ActivityId
            join owner in database.Organizers on activity.OrganizerId equals owner.OrganizerId
            join profile in database.UserProfiles on owner.IdentityUserId equals profile.IdentityUserId
            where request.RequestId == id
            select new { profile.IdentityUserId, profile.ProfileImage }).FirstOrDefaultAsync(cancellationToken);
        return Json(new { details, organizerPhoto = ProfilePhotoStorage.AdminUrl(organizer?.IdentityUserId, organizer?.ProfileImage) });
    }

    [HttpPost("/admin/activity-requests/{id:int}/offer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Prepare(int id, ActivityOfferForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Result("Check the account details of this offer.");
        return Result(await offers.PrepareAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), form, cancellationToken));
    }

    [HttpPost("/admin/activity-requests/{id:int}/email-offer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmailOffer(int id, [FromForm] int offerId, CancellationToken cancellationToken)
        => Result(await offers.SendEmailAsync(id, offerId, cancellationToken));

    [HttpPost("/admin/activity-requests/{id:int}/send-offer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendOffer(int id, [FromForm] int offerId, CancellationToken cancellationToken)
        => Result(await offers.SendToPortalAsync(id, offerId, cancellationToken));

    [HttpPost("/admin/activity-requests/{id:int}/reply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, ActivityOfferReplyForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Result("Write how and when the organizer answered, up to 300 characters.");
        return Result(await offers.ReplyAsync(id, form, cancellationToken));
    }

    [HttpPost("/admin/activity-requests/{id:int}/proposal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ActivityProposalEditForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Result("Check the activity details.");
        return Result(await offers.EditAsync(id, form, cancellationToken));
    }

    [HttpPost("/admin/activity-requests/{id:int}/receipt")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receipt(int id, PublicationReceiptForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Result("Enter the amount, the date and the transfer number.");
        return Result(await publication.RecordReceiptAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), form, cancellationToken));
    }

    [HttpPost("/admin/activity-requests/{id:int}/close-payment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClosePayment(int id, [FromForm] int offerId, [FromForm] bool confirmed,
        CancellationToken cancellationToken)
        => Result(await publicationCheckout.CloseExpiredAsync(id, offerId, confirmed, cancellationToken));

    [HttpPost("/admin/activity-requests/{id:int}/schedule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(int id, int offerId, CancellationToken cancellationToken)
        => Result(await publication.ScheduleAsync(id, offerId, cancellationToken));

    // The dates passed and nothing was paid, so the administrator closes the request.
    [HttpPost("/admin/activity-requests/{id:int}/close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id, [FromForm] int offerId, [FromForm] string? text,
        [FromForm] Guid submissionId, CancellationToken cancellationToken)
    {
        text = text?.Trim() ?? "";
        if (text != "" && ContactAnswerService.CheckText(text) is { } wrong) return Result(wrong);
        var error = await offers.CloseAsync(id, offerId, text, submissionId, cancellationToken);
        return error is null ? Ok(new { message = await answers.EmailClosingAsync(id, text, Request) }) : Result(error);
    }

    [HttpPost("/admin/activity-requests/{id:int}/message")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Message(int id, [FromForm] string? text, [FromForm] Guid submissionId,
        CancellationToken cancellationToken)
    {
        var result = await answers.WriteToOrganizerAsync(id, text?.Trim() ?? "", submissionId, Request, cancellationToken);
        return result.Succeeded ? Ok(new { message = result.Message }) : Result(result.Message);
    }

    [HttpPost("/admin/activity-requests/preview-clock")]
    [ValidateAntiForgeryToken]
    public IActionResult SetPreviewClock(DateTime? ammanTime)
    {
        if (!clock.CanPreview) return NotFound();
        if (!ModelState.IsValid || ammanTime is { Year: < 2000 }) return BadRequest();
        clock.Set(ammanTime);
        return NoContent();
    }

    private IActionResult Result(string? message) => message is null ? Ok() : BadRequest(new { message });
}
