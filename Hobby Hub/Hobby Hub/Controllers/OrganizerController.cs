using System.Security.Claims;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Services.Site;
using Hobby_Hub.ViewModels.Activities;
using Hobby_Hub.ViewModels.Site;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.Organizer)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrganizerController(ApplicationDbContext database, CatalogReadService catalog,
    ActivityOfferService offers, PublicationCheckoutService checkout, OrganizerSettlementService settlements,
    WorkspaceActivityService activities, WorkspaceStatisticsService statistics, InvoicePaperService papers,
    OrganizerConversationService conversations, PayPalSandboxClient payPal, PayPalPublicationService payPalFees) : Controller
{
    [HttpGet("/organizer")]
    public async Task<IActionResult> Dashboard(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();

        var rows = await activities.ReadAsync(organizer.OrganizerId, token);
        var numbers = await statistics.ReadAsync(organizer.OrganizerId, token);
        var proceeds = await settlements.ReadOrganizerProceedsAsync(organizer.OrganizerId, token);
        return View(new OrganizerDashboard(organizer.BusinessName, rows, numbers,
            proceeds.Where(item => item.Recorded).Sum(item => item.ShareFils),
            proceeds.Where(item => !item.Recorded).Sum(item => item.ShareFils)));
    }

    [HttpGet("/organizer/activities")]
    public async Task<IActionResult> Activities(string? view, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();

        // "review" and "booked" are the names in older links.
        var filter = view switch
        {
            "you" => "you",
            "wait" or "review" => "wait",
            "live" or "booked" => "live",
            _ => "all"
        };
        return View(new OrganizerActivitiesPage(await activities.ReadAsync(organizer.OrganizerId, token), filter));
    }

    [HttpGet("/organizer/fees")]
    public async Task<IActionResult> Fees(CancellationToken token) =>
        View(new OrganizerFeesPage(await SiteSettingsService.ReadRatesAsync(database, token)));

    // The number is the request number. The old /organizer/requests/7 is in LegacyUrlsController.
    [HttpGet("/organizer/activities/{id:int}")]
    public async Task<IActionResult> RequestDetails(int id, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();

        var row = (await activities.ReadAsync(organizer.OrganizerId, token)).SingleOrDefault(item => item.RequestId == id);
        if (row is null) return NotFound();
        var request = await database.ActivityRequests.AsNoTracking().SingleAsync(item => item.RequestId == id, token);
        var activity = await database.Activities.AsNoTracking().SingleAsync(item => item.ActivityId == row.ActivityId, token);
        var sessions = await database.ActivitySessions.AsNoTracking().Where(item => item.ActivityId == row.ActivityId)
            .OrderBy(item => item.StartsAt).ToListAsync(token);
        // The organizer sees an offer only after HobbyHub sends it.
        var offer = await database.ActivityOffers.AsNoTracking().Where(item => item.RequestId == id)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(token);
        if (offer?.SentAt is null) offer = null;
        var bill = await Bills(organizer.OrganizerId, id).SingleOrDefaultAsync(token);
        var canEditPayout = activity.TicketPriceFils > 0 &&
            !await database.OrganizerPayouts.AnyAsync(payout => payout.ActivityId == activity.ActivityId, token);
        // Another request can have the same title, so its updates stay on its own page.
        var lines = (await conversations.ReadAsync(organizer, token))
            .Where(item => item.Subject.Equals(activity.Title, StringComparison.OrdinalIgnoreCase))
            .SelectMany(item => item.Lines).Where(line => line.Update?.RequestId is null || line.Update.RequestId == id).ToList();
        var conversation = lines.Count == 0 ? null : new OrganizerConversation(activity.Title, lines);
        // Only what changed after the organizer’s last answer. Older changes were already read.
        var lastAnswer = await database.ActivityOffers.Where(item => item.RequestId == id).MaxAsync(item => item.RepliedAt, token);
        var changes = ActivityChanges.Merge(await database.OrganizerUpdates.Where(update => update.RequestId == id &&
                update.Text.StartsWith(ActivityChanges.Mark) && (lastAnswer == null || update.CreatedAt > lastAnswer))
            .OrderBy(update => update.CreatedAt).ThenBy(update => update.UpdateId).Select(update => update.Text).ToListAsync(token));
        return View(new OrganizerRequestDetails(row, activity, sessions, offer, bill?.Payment, canEditPayout,
            request.PayoutAccountName, request.PayoutProvider, request.PayoutAccountNumber, conversation, changes));
    }

    [HttpGet("/organizer/messages")]
    public async Task<IActionResult> Messages(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        return View(await conversations.ReadAsync(organizer, token));
    }

    [HttpPost("/organizer/activities/{id:int}/reply")]
    [HttpPost("/organizer/requests/{id:int}/reply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, [FromForm] int offerId, [FromForm] string decision,
        [FromForm] string? notes, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var owned = await database.ActivityRequests.AnyAsync(request => request.RequestId == id && database.Activities.Any(
            activity => activity.ActivityId == request.ActivityId && activity.OrganizerId == organizer.OrganizerId), token);
        if (!owned) return NotFound();

        var error = await offers.ReplyFromPortalAsync(id, offerId, decision, notes, organizer.OrganizerId, token);
        if (error is null) TempData["OfferMessage"] = "Your reply was sent to HobbyHub.";
        else TempData["OfferError"] = error;
        return RedirectToAction(nameof(RequestDetails), new { id });
    }

    [HttpPost("/organizer/activities/{id:int}/payout-details")]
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

        if (ReadPayoutAccount(holder, provider, identifier) is not { } account)
        {
            TempData["PayoutError"] = "Enter the name on the account, the bank and your Jordanian IBAN.";
            return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
        }

        await using var transaction = await database.Database.BeginTransactionAsync(token);
        var activity = await ActivitySeats.LockAsync(database, activityId.Value, token);
        if (activity?.OrganizerId != organizer.OrganizerId || activity.TicketPriceFils <= 0 ||
            await database.OrganizerPayouts.AnyAsync(payout => payout.ActivityId == activityId, token))
            return Conflict("You can change this account only before HobbyHub pays you.");

        if (await settlements.IsPlatformIbanAsync(account.Iban, id, token))
        {
            TempData["PayoutError"] = "Enter your own IBAN. This one belongs to HobbyHub.";
            return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
        }

        var request = await database.ActivityRequests.SingleAsync(row => row.RequestId == id, token);
        request.PayoutAccountName = account.Holder;
        request.PayoutProvider = account.Provider;
        request.PayoutMethod = "CliQ";
        request.PayoutAccountNumber = account.Iban;
        await database.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        TempData["PayoutMessage"] = "Your receiving account was saved for this activity.";
        return RedirectToAction(nameof(RequestDetails), null, new { id }, "payout-details");
    }

    // An activity from before the map has no pin. It can be added once; a later change needs HobbyHub, because people booked this place.
    [HttpPost("/organizer/activities/{id:int}/place")]
    [HttpPost("/organizer/requests/{id:int}/place")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPlace(int id, decimal? latitude, decimal? longitude, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var activity = await (from request in database.ActivityRequests
            join owned in database.Activities on request.ActivityId equals owned.ActivityId
            where request.RequestId == id && owned.OrganizerId == organizer.OrganizerId
            select owned).SingleOrDefaultAsync(token);
        if (activity is null) return NotFound();

        if (activity.Delivery != "InPerson" || activity.VenueLatitude is not null)
            TempData["PlaceError"] = "This activity already has its place. Write to HobbyHub to change it.";
        else if (!VenuePlace.IsInJordan(latitude, longitude))
            TempData["PlaceError"] = VenuePlace.Missing;
        else
        {
            activity.VenueLatitude = latitude;
            activity.VenueLongitude = longitude;
            await database.SaveChangesAsync(token);
            TempData["PlaceMessage"] = "The place was saved. Everyone can see it on the activity’s page now.";
        }
        return RedirectToAction(nameof(RequestDetails), null, new { id }, "place");
    }

    // The account in the profile only fills the form of the next activity. Each activity keeps its own confirmed account.
    [HttpPost("/organizer/profile/payout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePayoutAccount(string? holder, string? provider, string? identifier, CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var organizer = await database.Organizers.SingleOrDefaultAsync(
            row => row.IdentityUserId != null && row.IdentityUserId == accountId && row.IsActive, token);
        if (organizer is null) return Forbid();

        if (ReadPayoutAccount(holder, provider, identifier) is not { } account)
            TempData["PayoutError"] = "Enter the account holder, the bank or wallet, and your Jordanian IBAN.";
        else if (await settlements.IsPlatformIbanAsync(account.Iban, null, token))
            TempData["PayoutError"] = "Enter your own IBAN. This one belongs to HobbyHub.";
        else
        {
            organizer.PayoutAccountName = account.Holder;
            organizer.PayoutProvider = account.Provider;
            organizer.PayoutMethod = "CliQ";
            organizer.PayoutAccountNumber = account.Iban;
            await database.SaveChangesAsync(token);
            TempData["PayoutMessage"] = "Your account was saved. New activities start with it.";
        }
        return RedirectToAction(nameof(Profile), null, null, "payout");
    }

    private static (string Holder, string Provider, string Iban)? ReadPayoutAccount(string? holder, string? provider, string? identifier)
    {
        holder = holder?.Trim();
        provider = provider?.Trim();
        var iban = ActivitySubmissionRules.JordanianIban(identifier);
        return holder is { Length: >= 2 and <= 120 } && holder.Any(char.IsLetter) &&
            provider is { Length: >= 2 and <= 100 } && iban is not null ? (holder, provider, iban) : null;
    }

    [HttpGet("/organizer/payments")]
    public async Task<IActionResult> Payments(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var invoices = await Bills(organizer.OrganizerId).ToListAsync(token);
        var proceeds = await settlements.ReadOrganizerProceedsAsync(organizer.OrganizerId, token);
        var rows = await activities.ReadAsync(organizer.OrganizerId, token);
        return View(new OrganizerPaymentsPage(invoices, proceeds, rows.ToDictionary(row => row.ActivityId)));
    }

    [HttpGet("/organizer/payments/{id:int}")]
    public async Task<IActionResult> InvoiceDetails(int id, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        var bill = await Bills(organizer.OrganizerId, id).SingleOrDefaultAsync(token);
        if (bill is null) return NotFound();
        var paper = await papers.PublishingInvoiceAsync(id, organizer.OrganizerId, token);
        if (paper is null) return NotFound();
        var payable = bill.Invoice?.Status is null or "Issued" &&
            !ActivityOfferService.HasExpired(bill.Offer.PublishAt, DateTime.UtcNow);
        var canCheck = payable && checkout.Enabled && PublicationCheckoutService.HasStatusReference(bill.Payment);
        // An unfinished PayPal payment does not stop CliQ. The server closes it before CliQ starts.
        var cliqIsFree = bill.Payment is null or { Status: "Expired" } || PayPalCheckoutService.IsUnfinished(bill.Payment);
        return View(new OrganizerInvoicePage(bill, paper, payable && cliqIsFree && checkout.CanStart(bill.Offer),
            canCheck, canCheck && TempData["PublicationSimulationOffer"] is int approvedId && approvedId == bill.Offer.OfferId,
            payable && checkout.CanResumePayment(bill.Offer, bill.Payment),
            !payable || !payPal.Enabled ? null : new PayPalOption(payPal.ClientId!, $"/organizer/payments/{id}/paypal?offerId={bill.Offer.OfferId}",
                $"/organizer/payments/{id}?paid=1", paper.TotalFils, PayPalCheckoutService.IsUnfinished(bill.Payment),
                bill.Payment is { Method: "CliQ", Status: "Created" or "Pending" or "Unknown" })));
    }

    [HttpGet("/organizer/invoices/{id:int}")]
    public async Task<IActionResult> Invoice(int id, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        return Paper(await papers.PublishingInvoiceAsync(id, organizer.OrganizerId, token));
    }

    [HttpGet("/organizer/statements/{activityId:int}")]
    public async Task<IActionResult> Statement(int activityId, CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        return Paper(await papers.PayoutStatementAsync(activityId, organizer.OrganizerId, token));
    }

    private IActionResult Paper(InvoicePaper? paper)
    {
        if (paper is null) return NotFound();
        ViewData["Back"] = "/organizer/payments";
        return View("~/Views/Shared/InvoicePaper.cshtml", paper);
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
                try
                {
                    if (await payPalFees.HasTakenMoneyAsync(bill.Payment))
                    {
                        TempData["PublicationMessage"] = "PayPal already took this payment. Choose PayPal to finish it.";
                        break;
                    }
                }
                catch (PayPalException)
                {
                    TempData["PublicationMessage"] = "We can’t check your PayPal payment now. Try again in a moment, so you don’t pay twice.";
                    break;
                }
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

    // The PayPal button calls these two. The amount always comes from the saved offer.
    [HttpPost("/organizer/payments/{id:int}/paypal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartPayPal(int id, int offerId)
    {
        var organizer = await FindOrganizerAsync(CancellationToken.None);
        return organizer is null ? Forbid() : Json(await payPalFees.StartAsync(id, organizer.OrganizerId, offerId));
    }

    [HttpPost("/organizer/payments/{id:int}/paypal/finish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinishPayPal(int id, int offerId)
    {
        var organizer = await FindOrganizerAsync(CancellationToken.None);
        return organizer is null ? Forbid() : Json(await payPalFees.FinishAsync(id, organizer.OrganizerId, offerId));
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
        join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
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
        select new OrganizerInvoiceRow(request.RequestId, activity.Title, offer, invoice, payment, hobby.Slug);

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
        if (!OrganizerProfileRules.IsValidBusinessName(businessName) || !OrganizerProfileRules.IsValidContactName(contactName) ||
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

        organizer.BusinessName = businessName!;
        organizer.ContactName = contactName;
        organizer.Phone = phone;
        profile.FullName = contactName!;
        await ProfilePhotoStorage.SaveChangesAsync(database, profile, profilePhoto, extension, token);
        TempData["ProfileSaved"] = "Your profile was updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet("/organizer/activities/new")]
    public async Task<IActionResult> NewActivity(CancellationToken token)
    {
        var organizer = await FindOrganizerAsync(token);
        if (organizer is null) return Forbid();
        ViewData["Organizer"] = organizer;
        ViewData["Rates"] = await SiteSettingsService.ReadRatesAsync(database, token);
        // The hobbies this organizer already hosts come first in the form, the latest one on top.
        ViewData["MyHobbies"] = await (from activity in database.Activities
            join hobby in database.Hobbies on activity.HobbyId equals hobby.HobbyId
            where activity.OrganizerId == organizer.OrganizerId
            group activity.ActivityId by hobby.Slug into hosted
            orderby hosted.Max() descending
            select hosted.Key).ToListAsync(token);
        return View("~/Views/Public/Partner.cshtml", await catalog.GetCategoriesAsync(token));
    }

    private Task<Organizer?> FindOrganizerAsync(CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return database.Organizers.AsNoTracking().SingleOrDefaultAsync(
            organizer => organizer.IdentityUserId != null && organizer.IdentityUserId == accountId && organizer.IsActive, token);
    }
}
