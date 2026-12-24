using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Activities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.Organizer)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrganizerController(ApplicationDbContext database, CatalogReadService catalog,
    ActivityOfferService offers, PublicationCheckoutService checkout, OrganizerSettlementService settlements) : Controller
{
    [HttpGet("/organizer")]
    [HttpGet("/organizer/activities")]
    public async Task<IActionResult> Dashboard(string? view, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();

        var activities = await (from activity in database.Activities.AsNoTracking()
            join request in database.ActivityRequests.AsNoTracking() on activity.ActivityId equals request.ActivityId
            where activity.OrganizerId == organizer.OrganizerId
            orderby request.SubmittedAt descending
            select new OrganizerActivityRow(request.RequestId,
                database.ActivityOffers.Where(offer => offer.RequestId == request.RequestId)
                    .OrderByDescending(offer => offer.VersionNumber).Select(offer => offer.SentAt != null).FirstOrDefault(),
                activity.Title, request.ReviewStatus,
                activity.Capacity, database.Enrollments.Count(enrollment =>
                    enrollment.ActivityId == activity.ActivityId && enrollment.Status == "Confirmed"), request.SubmittedAt))
            .ToListAsync(token);

        var isList = Request.Path == "/organizer/activities";
        if (isList)
        {
            ViewData["ActivityFilter"] = view;
            activities = view switch
            {
                "review" => activities.Where(row => row.Status == "Review" ||
                    row.Status == "AwaitingReply" && !row.OfferAvailable).ToList(),
                "booked" => activities.Where(row => row.ConfirmedBookings > 0).ToList(),
                _ => activities
            };
        }
        string? heroImage = null;
        if (!isList)
        {
            heroImage = await (from activity in database.Activities.AsNoTracking()
                join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
                where activity.OrganizerId == organizer.OrganizerId && hobby.HomeImagePath != null &&
                    activity.Status != "Cancelled"
                group activity by new { hobby.HobbyId, hobby.HomeImagePath } into groupByHobby
                orderby groupByHobby.Count(activity => activity.Status == "Published") descending,
                    groupByHobby.Count() descending, groupByHobby.Max(activity => activity.CreatedAt) descending,
                    groupByHobby.Key.HobbyId
                select groupByHobby.Key.HomeImagePath).FirstOrDefaultAsync(token);
            if (heroImage is not null) heroImage = "/" + heroImage.TrimStart('/');
        }
        return View(isList ? "Activities" : "Dashboard", new OrganizerDashboard(organizer.BusinessName, activities, heroImage));
    }

    [HttpGet("/organizer/requests/{id:int}")]
    public async Task<IActionResult> RequestDetails(int id, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var details = await ReadRequestAsync(id, organizer.OrganizerId, token);
        return details is null ? NotFound() : View(details);
    }

    [HttpPost("/organizer/requests/{id:int}/reply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, [FromForm] int offerId, [FromForm] string decision,
        [FromForm] string? notes, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var details = await ReadRequestAsync(id, organizer.OrganizerId, token);
        if (details is null) return NotFound();

        var error = await offers.ReplyFromPortalAsync(id, offerId, decision, notes, organizer.OrganizerId, token);
        if (error is null) TempData["OfferMessage"] = "Your reply was sent to HobbyHub.";
        else TempData["OfferError"] = error;
        return RedirectToAction(nameof(RequestDetails), new { id });
    }

    private Task<OrganizerRequestDetails?> ReadRequestAsync(int id, int organizerId, CancellationToken token) =>
        (from request in database.ActivityRequests.AsNoTracking()
         join activity in database.Activities on request.ActivityId equals activity.ActivityId
         where request.RequestId == id && activity.OrganizerId == organizerId
         let latest = database.ActivityOffers.Where(offer => offer.RequestId == id)
             .OrderByDescending(offer => offer.VersionNumber).FirstOrDefault()
         select new OrganizerRequestDetails(new OrganizerActivityRow(id, latest != null && latest.SentAt != null,
             activity.Title, request.ReviewStatus, activity.Capacity, database.Enrollments.Count(enrollment =>
                 enrollment.ActivityId == activity.ActivityId && enrollment.Status == "Confirmed"), request.SubmittedAt),
             activity.Description, latest != null && latest.SentAt != null ? latest : null,
             activity.TicketPriceFils > 0 && !database.OrganizerPayouts.Any(payout => payout.ActivityId == activity.ActivityId),
             request.PayoutAccountName, request.PayoutProvider, request.PayoutAccountNumber)).SingleOrDefaultAsync(token);

    [HttpPost("/organizer/requests/{id:int}/payout-details")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePayoutDetails(int id, string? holder, string? provider, string? identifier,
        CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var activityId = await (from row in database.ActivityRequests
            join owned in database.Activities on row.ActivityId equals owned.ActivityId
            where row.RequestId == id && owned.OrganizerId == organizer.OrganizerId
            select (int?)owned.ActivityId).SingleOrDefaultAsync(token);
        if (activityId is null) return NotFound();

        holder = holder?.Trim();
        provider = provider?.Trim();
        var iban = ActivitySubmissionRules.JordanianIban(identifier);
        if (holder is not { Length: >= 2 and <= 120 } || !holder.Any(char.IsLetter) || provider is not { Length: >= 2 and <= 100 } || iban is null)
        {
            TempData["PayoutError"] = "Enter the account holder, provider and the organizer’s Jordanian IBAN.";
            return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
        }

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var activity = await ActivitySeats.LockAsync(database, activityId.Value, token);
        if (activity?.OrganizerId != organizer.OrganizerId || activity.TicketPriceFils <= 0 ||
            await database.OrganizerPayouts.AnyAsync(payout => payout.ActivityId == activityId, token))
            return Conflict("Payout details can only be updated before settlement.");

        if (await settlements.IsPlatformIbanAsync(iban, id, token))
        {
            TempData["PayoutError"] = "Enter your payout IBAN. This IBAN is used by HobbyHub to collect publication fees.";
            return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
        }

        var request = await database.ActivityRequests.SingleAsync(row => row.RequestId == id, token);
        request.PayoutAccountName = holder;
        request.PayoutProvider = provider;
        request.PayoutMethod = "CliQ";
        request.PayoutAccountNumber = iban;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        TempData["PayoutMessage"] = "Your receiving account was saved for this activity.";
        return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
    }

    [HttpGet("/organizer/payments")]
    public async Task<IActionResult> Payments(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var invoices = await Bills(organizer.OrganizerId).ToListAsync(token);
        var proceeds = await settlements.ReadOrganizerProceedsAsync(organizer.OrganizerId, token);
        return View(new OrganizerPaymentsPage(invoices, proceeds));
    }

    [HttpGet("/organizer/payments/{id:int}")]
    public async Task<IActionResult> InvoiceDetails(int id, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var bill = await Bills(organizer.OrganizerId, id).SingleOrDefaultAsync(token);
        if (bill is null) return NotFound();
        var payable = bill.Invoice?.Status is null or "Issued" &&
            !ActivityOfferService.HasExpired(bill.Offer.PublishAt, DateTime.UtcNow);
        var canCheck = payable && checkout.Enabled && bill.Payment is
            { ExecutionMode: "Sandbox", Status: "Pending", ProviderMessageId: not null, ProviderInstructionId: not null };
        return View(new OrganizerInvoicePage(bill, payable && bill.Payment is null && checkout.CanStart(bill.Offer),
            canCheck, canCheck && TempData["PublicationSimulationOffer"] is int approvedId && approvedId == bill.Offer.OfferId,
            payable && checkout.CanResumePayment(bill.Offer, bill.Payment)));
    }

    [HttpPost("/organizer/payments/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id, [FromForm] int offerId, [FromForm] string operation, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var bill = await Bills(organizer.OrganizerId, id).SingleOrDefaultAsync(token);
        if (bill is null) return NotFound();
        if (bill.Offer.OfferId != offerId) return Conflict();
        switch (operation)
        {
            case "start":
                TempData["PublicationMessage"] = await checkout.StartAsync(id, organizer.OrganizerId, offerId, token);
                await CheckPublicationAsync(id, organizer.OrganizerId, offerId, token, keepStartMessage: true);
                break;
            case "check":
                await CheckPublicationAsync(id, organizer.OrganizerId, offerId, token);
                break;
            case "simulate":
                TempData["PublicationMessage"] = await checkout.SimulateAsync(id, organizer.OrganizerId, offerId, token);
                break;
            default:
                return BadRequest();
        }
        return RedirectToAction(nameof(InvoiceDetails), new { id });
    }

    private async Task CheckPublicationAsync(int id, int organizerId, int offerId, CancellationToken token,
        bool keepStartMessage = false)
    {
        var result = await checkout.CheckAsync(id, organizerId, offerId, token);
        if (!keepStartMessage || result.State != "unavailable") TempData["PublicationMessage"] = result.Message;
        if (result.State == "simulationAvailable") TempData["PublicationSimulationOffer"] = offerId;
    }

    private IQueryable<OrganizerInvoiceRow> Bills(int organizerId, int? requestId = null) =>
        from request in database.ActivityRequests.AsNoTracking()
        join activity in database.Activities on request.ActivityId equals activity.ActivityId
        where activity.OrganizerId == organizerId && (requestId == null || request.RequestId == requestId) &&
            (request.ReviewStatus == "AwaitingFees" ||
            request.ReviewStatus == "ReadyToPublish" || request.ReviewStatus == "Published")
        let offer = database.ActivityOffers.Where(offer => offer.RequestId == request.RequestId)
            .OrderByDescending(offer => offer.VersionNumber).FirstOrDefault()
        where offer != null && offer.ReplyDecision == "Accepted" && offer.ListingFeeFils + offer.HomepageFeeFils > 0
        let invoice = database.Invoices.FirstOrDefault(invoice => invoice.OfferId == offer.OfferId)
        let payment = database.PaymentTransactions.Where(payment => invoice != null && payment.InvoiceId == invoice.InvoiceId &&
            payment.Purpose == "PublicationPayment").OrderByDescending(payment => payment.TransactionId).FirstOrDefault()
        orderby offer.RepliedAt descending
        select new OrganizerInvoiceRow(request.RequestId, activity.Title, offer, invoice, payment);

    [HttpGet("/organizer/profile")]
    public async Task<IActionResult> Profile(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var photo = await database.UserProfiles.AsNoTracking().Where(row => row.IdentityUserId == organizer.IdentityUserId)
            .Select(row => row.ProfileImage).SingleOrDefaultAsync(token);
        ViewData["HasProfilePhoto"] = ProfilePhotoStorage.ExistingPath(photo) is not null;
        return View(organizer);
    }

    [HttpPost("/organizer/profile")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> SaveProfile(string? businessName, string? contactName, string? phone,
        IFormFile? profilePhoto, CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var organizer = await database.Organizers.SingleOrDefaultAsync(
            row => row.IdentityUserId != null && row.IdentityUserId == accountId && row.IsActive, token);
        if (organizer is null) return Forbid();

        businessName = businessName?.Trim();
        contactName = contactName?.Trim();
        phone = phone?.Trim();
        if (businessName is not { Length: >= 2 and <= 150 } ||
            contactName is not { Length: >= 2 and <= 120 } ||
            phone is null || !JordanianMobile.IsValid(phone))
        {
            TempData["ProfileError"] = "Enter an organization name, contact name and a 10-digit Jordanian mobile number.";
            return RedirectToAction(nameof(Profile));
        }

        var extension = profilePhoto is null ? null : await ProfilePhotoStorage.GetExtensionAsync(profilePhoto, token);
        if (profilePhoto is not null && extension is null)
        {
            TempData["ProfileError"] = "Choose a JPG or PNG image up to 2 MB.";
            return RedirectToAction(nameof(Profile));
        }

        var profile = await database.UserProfiles.SingleOrDefaultAsync(row => row.IdentityUserId == accountId, token);
        if (profile is null) return NotFound();

        organizer.BusinessName = businessName;
        organizer.ContactName = contactName;
        organizer.Phone = phone;
        profile.FullName = contactName;
        await ProfilePhotoStorage.SaveChangesAsync(database, profile, profilePhoto, extension, token);
        TempData["ProfileSaved"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet("/pages/partner/partner.html")]
    public async Task<IActionResult> NewActivity(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        ViewData["Organizer"] = organizer;
        return View("~/Views/Public/Partner.cshtml", await catalog.GetCategoriesAsync(token));
    }

    private Task<Organizer?> FindOrganizerAsync(CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return database.Organizers.AsNoTracking().SingleOrDefaultAsync(
            organizer => organizer.IdentityUserId != null && organizer.IdentityUserId == accountId && organizer.IsActive, token);
    }
}
