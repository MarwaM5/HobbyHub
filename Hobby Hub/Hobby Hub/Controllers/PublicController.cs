using Hobby_Hub.Models;
using Hobby_Hub.Services.Accounts;
using Hobby_Hub.Services.Catalog;
using Hobby_Hub.ViewModels.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class PublicController(CatalogReadService catalog, PublishedActivityReadService activities,
    MemberIdentityService memberIdentity) : Controller
{
    // The controller name says nothing to a visitor, so these pages have a short address: /About, not /Public/About.
    [HttpGet("/")]
    public async Task<IActionResult> Home(CancellationToken cancellationToken)
    {
        var categories = await catalog.GetCategoriesAsync(cancellationToken);
        var featured = await activities.GetFeaturedAsync(cancellationToken);
        return View(new HomeCatalogViewModel(categories, featured));
    }

    [HttpGet("/About")]
    public IActionResult About() => View();

    [HttpGet("/Contact")]
    public async Task<IActionResult> Contact([FromQuery] string? from)
    {
        var member = from == "member" && User.Identity?.IsAuthenticated == true && !User.IsInRole(AccountRoles.Organizer)
            ? await memberIdentity.GetAsync(User)
            : null;
        return View(member);
    }

    [HttpGet("/Privacy")]
    public IActionResult Privacy() => View();

    [HttpGet("/Terms")]
    public IActionResult Terms() => View();

    [HttpGet("/Discover")]
    public IActionResult Discover() => View();

    [HttpGet("/Classes")]
    public IActionResult Classes() => View();

    [HttpGet("/Communities")]
    public IActionResult Communities() => View();

    [HttpGet("/Journey")]
    public IActionResult Journey() => View();

    [HttpGet("/Ideas")]
    public IActionResult Ideas() => View();

    [HttpGet("/Category/{id?}")]
    public async Task<IActionResult> Category(string? id, CancellationToken cancellationToken)
    {
        var category = await catalog.GetCategoryAsync(string.IsNullOrWhiteSpace(id) ? null : id, cancellationToken);
        if (category is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
        }

        return View(category);
    }
}
