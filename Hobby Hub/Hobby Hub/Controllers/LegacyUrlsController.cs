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

    [HttpGet("/pages/home/home.html")]
    public IActionResult Home() => RedirectToAction("Home", "Public");

    [HttpGet("/pages/about/about.html")]
    public IActionResult About() => RedirectToAction("About", "Public");

    [HttpGet("/pages/privacy/privacy.html")]
    public IActionResult Privacy() => RedirectToAction("Privacy", "Public");

    [HttpGet("/pages/terms/terms.html")]
    public IActionResult Terms() => RedirectToAction("Terms", "Public");

    [HttpGet("/pages/hobbyDiscovery/hobbyDiscovery.html")]
    public IActionResult Discover() => RedirectToAction("Discover", "Public");

    [HttpGet("/pages/communities/introCommunities/introCommunities.html")]
    public IActionResult Communities() => RedirectToAction("Communities", "Public");

    [HttpGet("/pages/journey/introJourney/journeyIntro.html")]
    public IActionResult Journey() => RedirectToAction("Journey", "Public");

    [HttpGet("/pages/ai/introAI/aiIntro.html")]
    public IActionResult Ideas() => RedirectToAction("Ideas", "Public");

    [HttpGet("/pages/contact/contact.html")]
    public IActionResult Contact(string? from) => RedirectToAction("Contact", "Public", new { from });

    [HttpGet("/pages/classes/classesIntro/classesIntro.html")]
    public IActionResult ClassesIntro(string? hobby) => RedirectToAction("Classes", "Public", new { hobby });

    [HttpGet("/pages/category/category.html")]
    public IActionResult Category(string? c) => RedirectToAction("Category", "Public", new { id = c });
}
