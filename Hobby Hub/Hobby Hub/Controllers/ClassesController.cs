using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.ViewModels.Site;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class ClassesController(PublishedActivityReadService activities, CatalogReadService catalog,
    FreeEnrollmentService freeEnrollment) : Controller
{
    [HttpGet("/pages/classes/classesBrowse/classesBrowse.html")]
    public async Task<IActionResult> Browse(CancellationToken cancellationToken)
    {
        var signedIn = User.Identity?.IsAuthenticated == true;
        var cards = await activities.GetBrowseAsync(signedIn, cancellationToken);
        var categories = await catalog.GetCategoriesAsync(cancellationToken);
        return View(new ActivityBrowseViewModel(cards, categories));
    }

    // No address here, so the route in Program.cs gives /Classes/Details/{id}.
    [HttpGet]
    public async Task<IActionResult> Details(string? id, CancellationToken cancellationToken)
    {
        // Existing demo enrollments still link here by their original IDs.
        if (!int.TryParse(id, out var activityId))
        {
            return View();
        }

        ViewData["DatabaseActivity"] = true;
        ActivityDetailsViewModel? activity;
        try
        {
            activity = await activities.GetDetailsAsync(activityId,
                User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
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
    [HttpGet("/pages/classes/checkout/checkout.html")]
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
            if (receipt is null) return LocalRedirect("/pages/profile/profile.html#myEnrollments");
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
                    $"/pages/classes/checkout/checkout.html?id={id}&paid=1", (long)(activity.PriceJod * 1000), payPalStarted,
                    attempt is { Method: "CliQ", Status: "Created" or "Pending" or "Unknown" });
            ViewData["CliqLocalDemo"] = attempt?.ExecutionMode == "Demo" ||
                configuration.GetValue<bool>("CliqSandbox:UseLocalDemo");
        }
        return View(activity);
    }

    [HttpGet("/pages/liveSession/liveSession.html")]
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
