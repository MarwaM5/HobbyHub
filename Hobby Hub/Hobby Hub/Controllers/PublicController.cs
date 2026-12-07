using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class PublicController(CatalogReadService catalog, PublishedActivityReadService activities,
    MemberIdentityService memberIdentity) : Controller
{
    [HttpGet("/pages/home/home.html")]
    public async Task<IActionResult> Home(CancellationToken cancellationToken)
    {
        var categories = await catalog.GetCategoriesAsync(cancellationToken);
        var featured = await activities.GetFeaturedAsync(cancellationToken);
        return View(new HomeCatalogViewModel(categories, featured));
    }

    [HttpGet("/pages/about/about.html")]
    public IActionResult About() => View();

    [HttpGet("/pages/contact/contact.html")]
    public async Task<IActionResult> Contact([FromQuery] string? from)
    {
        var member = from == "member" && User.Identity?.IsAuthenticated == true
            ? await memberIdentity.GetAsync(User)
            : null;
        return View(member);
    }

    [HttpGet("/pages/partner/partner.html")]
    public async Task<IActionResult> Partner(CancellationToken cancellationToken) =>
        View(await catalog.GetCategoriesAsync(cancellationToken));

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
    public async Task<IActionResult> Category(string? c, CancellationToken cancellationToken)
    {
        var category = await catalog.GetCategoryAsync(string.IsNullOrWhiteSpace(c) ? null : c, cancellationToken);
        if (category is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return View(category);
    }
}
