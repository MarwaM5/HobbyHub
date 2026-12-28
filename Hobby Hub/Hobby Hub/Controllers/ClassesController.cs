using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Discovery;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class ClassesController(PublishedActivityReadService activities, CatalogReadService catalog,
    FreeEnrollmentService freeEnrollment) : Controller
{
    // The pages here have no address of their own, so the route in Program.cs gives
    // /Classes/Browse, /Classes/Details/{id} and /Classes/LiveSession/{id}.
    [HttpGet]
    public async Task<IActionResult> Browse(CancellationToken cancellationToken)
    {
        var signedIn = User.Identity?.IsAuthenticated == true;
        var cards = await activities.GetBrowseAsync(signedIn, cancellationToken);
        var categories = await catalog.GetCategoriesAsync(cancellationToken);
        return View(new ActivityBrowseViewModel(cards, categories));
    }

    [HttpGet]
    public async Task<IActionResult> Details(string? id, [FromServices] DiscoverySavedHobbies savedHobbies,
        CancellationToken cancellationToken)
    {
        // Existing demo enrollments still link here by their original IDs.
        if (!int.TryParse(id, out var activityId))
        {
            return View();
        }

        ViewData["DatabaseActivity"] = true;
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ActivityDetailsViewModel? activity;
        try
        {
            activity = await activities.GetDetailsAsync(activityId, accountId, cancellationToken);
            if (activity is not null)
            {
                // "You might also like": the same hobby first, then the same category.
                var published = await activities.GetBrowseAsync(accountId is not null, cancellationToken);
                ViewData["Similar"] = published
                    .Where(other => other.Id != activity.Id && other.Seats > 0 &&
                        (other.HobbyId == activity.HobbyId || other.CategoryId == activity.CategoryId))
                    .OrderByDescending(other => other.HobbyId == activity.HobbyId).ThenBy(other => other.NextStartsAt)
                    .Take(3).ToList();
            }
            if (activity is not null && accountId is not null && User.IsInRole(AccountRoles.User))
            {
                var saved = await savedHobbies.GetSavedSlugsAsync(accountId, cancellationToken);
                ViewData["HobbySaved"] = saved.Contains(activity.HobbyId);
            }
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        if (activity is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return View(activity);
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpPost("/pages/classes/activities/{id:int}/enrollment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int id, CancellationToken cancellationToken)
    {
        var result = await freeEnrollment.EnrollAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
        return result switch
        {
            FreeEnrollmentResult.Confirmed => NoContent(),
            FreeEnrollmentResult.MemberRequired => Forbid(),
            FreeEnrollmentResult.SoldOut => Conflict(new { message = "This activity is sold out." }),
            FreeEnrollmentResult.PaymentRequired => Conflict(new { message = "This activity requires payment." }),
            FreeEnrollmentResult.PaymentPending => Conflict(new { message = "A payment for this activity is not finished yet." }),
            _ => Conflict(new { message = "Bookings are closed or this activity is unavailable." })
        };
    }

    [Authorize(Roles = AccountRoles.User)]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Checkout(int id, [FromServices] CliqCheckoutService payment, [FromServices] InvoicePaperService papers,
        [FromServices] PayPalSandboxClient payPal,
        [FromServices] IWebHostEnvironment environment, [FromServices] IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null) return Forbid();
        var activity = await activities.GetDetailsAsync(id, accountId, cancellationToken);
        if (activity is null || activity.PriceJod <= 0) return View();
        if (activity.IsEnrolled)
        {
            // A paid booking shows its receipt. A free booking has nothing to show here.
            var enrollmentId = await papers.FindEnrollmentAsync(id, accountId, cancellationToken);
            var receipt = enrollmentId is null ? null : await papers.BookingReceiptAsync(enrollmentId.Value, null, cancellationToken);
            if (receipt is null) return RedirectToAction("Profile", "Member", null, "myEnrollments");
            ViewData["Receipt"] = receipt;
            ViewData["EnrollmentId"] = enrollmentId;
            return View(activity);
        }
        var sandboxEnabled = environment.IsDevelopment() && configuration.GetValue<int>("CliqSandbox:TestHoldMinutes") > 0;
        ViewData["CliqSandboxEnabled"] = sandboxEnabled;
        if (sandboxEnabled)
        {
            var attempt = await payment.FindAttemptAsync(id, accountId, cancellationToken);
            var payPalStarted = PayPalCheckoutService.IsUnfinished(attempt);
            ViewData["CliqAttemptStatus"] = payPalStarted ? null : attempt?.Status;
            if (payPal.Enabled)
                ViewData["PayPal"] = new PayPalOption(payPal.ClientId!, $"/pages/classes/checkout/{id}/paypal",
                    $"/Classes/Checkout/{id}?paid=1", (long)(activity.PriceJod * 1000), payPalStarted,
                    attempt is { Method: "CliQ", Status: "Created" or "Pending" or "Unknown" });
            ViewData["CliqLocalDemo"] = attempt?.ExecutionMode == "Demo" ||
                configuration.GetValue<bool>("CliqSandbox:UseLocalDemo");
        }
        return View(activity);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> LiveSession(int? id, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true) return View();
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is not { } activityId || accountId is null) return View();

        var session = await activities.GetOnlineSessionAsync(activityId, accountId, cancellationToken);
        if (session is null)
        {
            var activity = await activities.GetDetailsAsync(activityId, accountId, cancellationToken);
            ViewData["EnrollmentRequired"] = activity is { Delivery: "Online", IsEnrolled: false };
            Response.StatusCode = ViewData["EnrollmentRequired"] is true
                ? StatusCodes.Status403Forbidden : StatusCodes.Status404NotFound;
        }

        return View(session);
    }
}
