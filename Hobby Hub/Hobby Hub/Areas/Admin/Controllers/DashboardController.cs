using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController(ApplicationDbContext database, ActivityPreviewClock previewClock,
    OrganizerSettlementService settlements, TimeProvider clock) : Controller
{
    [HttpGet("/admin/dashboard/overview")]
    public async Task<IActionResult> Overview(CancellationToken token)
    {
        var now = previewClock.UtcNow;
        var bookingNow = clock.GetUtcNow().UtcDateTime;
        var listed = await (from activity in database.Activities
                            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                            join category in database.Categories on activity.CategoryId equals category.CategoryId
                            where activity.Status == "Published" && activity.PublishAt <= now &&
                                now < activity.BookingClosesAt && hobby.IsActive && hobby.Category.IsActive && category.IsActive
                            select activity.ActivityId).CountAsync(token);

        var activeBookings = await database.Enrollments.Where(enrollment => enrollment.Status == "Confirmed" ||
                enrollment.Status == "PendingPayment" && enrollment.HoldExpiresAt > bookingNow)
            .GroupBy(enrollment => new { enrollment.Status, IsPaid = enrollment.BookedPriceFils > 0 })
            .Select(group => new { group.Key, Count = group.Count() }).ToListAsync(token);
        var paid = activeBookings.Where(group => group.Key.Status == "Confirmed" && group.Key.IsPaid).Sum(group => group.Count);
        var free = activeBookings.Where(group => group.Key.Status == "Confirmed" && !group.Key.IsPaid).Sum(group => group.Count);
        var waiting = activeBookings.Where(group => group.Key.Status == "PendingPayment").Sum(group => group.Count);

        var pendingFees = await database.ActivityRequests.Where(request => request.ReviewStatus == "AwaitingFees")
            .Select(request => database.ActivityOffers.Where(offer => offer.RequestId == request.RequestId)
                .OrderByDescending(offer => offer.VersionNumber)
                .Select(offer => offer.PublishAt > bookingNow ? (long?)(offer.ListingFeeFils + offer.HomepageFeeFils) : null)
                .FirstOrDefault()).Where(fee => fee.HasValue).Select(fee => fee!.Value).ToListAsync(token);

        var receipts = await (from invoice in database.Invoices.AsNoTracking()
                              where invoice.Status == "Paid" && database.PaymentTransactions.Any(payment =>
                                  payment.InvoiceId == invoice.InvoiceId && payment.Purpose == "PublicationPayment" &&
                                  (payment.ExecutionMode == "External" || payment.ExecutionMode == "Demo") &&
                                  payment.Status == "Succeeded" && payment.AmountFils == invoice.ListingChargeFils + invoice.HomepageChargeFils)
                              select new { invoice.ListingChargeFils, invoice.HomepageChargeFils }).ToListAsync(token);

        return Json(new
        {
            Users = await database.UserProfiles.CountAsync(profile =>
                (from membership in database.UserRoles
                 join role in database.Roles on membership.RoleId equals role.Id
                 where role.Name == AccountRoles.User
                 select membership.UserId).Contains(profile.IdentityUserId), token),
            Listed = listed,
            TotalBookings = paid + free + waiting,
            Communities = await database.Communities.CountAsync(token),
            Paid = paid,
            Free = free,
            Waiting = waiting,
            PendingFees = pendingFees.Count,
            PendingFeesFils = pendingFees.Sum(),
            Drafts = await database.Activities.CountAsync(activity => activity.Status == "Draft", token),
            Requests = await database.ActivityRequests.CountAsync(request =>
                request.ReviewStatus != "Published" && request.ReviewStatus != "Declined", token),
            Unread = await database.ContactMessages.CountAsync(message => message.Status == "New", token),
            ListingIncomeFils = receipts.Sum(receipt => receipt.ListingChargeFils),
            HomepageIncomeFils = receipts.Sum(receipt => receipt.HomepageChargeFils),
            Settlement = await settlements.ReadDashboardTotalsAsync(token)
        });
    }

    [HttpGet("/admin/dashboard/messages")]
    public async Task<IActionResult> Messages(CancellationToken token)
    {
        var messages = await database.ContactMessages.AsNoTracking()
            .Where(message => message.Status != "Archived").OrderByDescending(message => message.MessageId)
            .Select(message => new
            {
                Id = message.MessageId, Name = message.SenderName, Email = message.SenderEmail,
                Message = message.Body, IsNew = message.Status == "New"
            }).ToListAsync(token);
        return Json(messages);
    }

    [HttpPost("/admin/dashboard/messages/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromBody] ReadContactMessages? input, CancellationToken token)
    {
        if (!ModelState.IsValid || input is not { ThroughId: > 0 }) return BadRequest();
        await database.ContactMessages.Where(message => message.Status == "New" && message.MessageId <= input.ThroughId)
            .ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, "Read"), token);
        var unread = await database.ContactMessages.CountAsync(message => message.Status == "New", token);
        return Json(new { unread });
    }
}

public record ReadContactMessages(int ThroughId);
