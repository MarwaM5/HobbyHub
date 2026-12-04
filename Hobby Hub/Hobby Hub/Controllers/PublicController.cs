using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class PublicController : Controller
{
    [HttpGet("/pages/home/home.html")]
    public IActionResult Home() => View();

    [HttpGet("/pages/about/about.html")]
    public IActionResult About() => View();

    [HttpGet("/pages/contact/contact.html")]
    public IActionResult Contact() => View();

    [HttpGet("/pages/partner/partner.html")]
    public IActionResult Partner() => View();

    [HttpGet("/pages/privacy/privacy.html")]
    public IActionResult Privacy() => View();

    [HttpGet("/pages/terms/terms.html")]
    public IActionResult Terms() => View();

    [HttpGet("/pages/hobbyDiscovery/hobbyDiscovery.html")]
    public IActionResult Discover() => View();

    [HttpGet("/pages/classes/classesIntro/classesIntro.html")]
    public IActionResult Classes() => View();

    [HttpGet("/pages/communities/introCommunities/introCommunities.html")]
    public IActionResult Communities() => View();

    [HttpGet("/pages/journey/introJourney/journeyIntro.html")]
    public IActionResult Journey() => View();

    [HttpGet("/pages/ai/introAI/aiIntro.html")]
    public IActionResult Ideas() => View();

    [HttpGet("/pages/category/category.html")]
    public IActionResult Category() => View();
}
