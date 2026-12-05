using Hobby_Hub.Services.Catalog;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class ClassesController(PublishedActivityReadService activities, CatalogReadService catalog) : Controller
{
    [HttpGet("/pages/classes/classesBrowse/classesBrowse.html")]
    public async Task<IActionResult> Browse(CancellationToken cancellationToken)
    {
        var signedIn = User.Identity?.IsAuthenticated == true;
        var cards = await activities.GetBrowseAsync(signedIn, cancellationToken);
        var categories = await catalog.GetCategoriesAsync(cancellationToken);
        return View(new ActivityBrowseViewModel(cards, categories));
    }

    [HttpGet("/pages/classes/classesDetails/classesDetails.html")]
    public async Task<IActionResult> Details(string? id, CancellationToken cancellationToken)
    {
        // Existing demo enrollments still link here by their original IDs.
        if (!int.TryParse(id, out var activityId))
        {
            return View();
        }

        ViewData["DatabaseActivity"] = true;
        var activity = await activities.GetDetailsAsync(activityId,
            User.Identity?.IsAuthenticated == true, cancellationToken);
        if (activity is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return View(activity);
    }

    [Authorize]
    [HttpGet("/pages/classes/checkout/checkout.html")]
    public IActionResult Checkout() => View();

    [HttpGet("/pages/liveSession/liveSession.html")]
    public IActionResult LiveSession() => View();
}
