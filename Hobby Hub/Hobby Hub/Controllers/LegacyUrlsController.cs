using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

// Old .html addresses in bookmarks and emails. Each one sends the visitor to the new address of the same page.
public class LegacyUrlsController : Controller
{
    [HttpGet("/pages/classes/classesBrowse/classesBrowse.html")]
    public IActionResult Classes(string? hobby) => RedirectToAction("Browse", "Classes", new { hobby });

    [HttpGet("/pages/classes/classesDetails/classesDetails.html")]
    public IActionResult ActivityDetails(string? id) => RedirectToAction("Details", "Classes", new { id });

    [HttpGet("/pages/liveSession/liveSession.html")]
    public IActionResult LiveSession(string? id) => RedirectToAction("LiveSession", "Classes", new { id });
}
