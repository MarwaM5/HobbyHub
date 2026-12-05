using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

public class CommunitiesController : Controller
{
    [HttpGet("/pages/communities/communitiesBrowse/communitiesBrowse.html")]
    public IActionResult Browse() => View();

    [Authorize]
    [HttpGet("/pages/community/communityFeed/communityFeed.html")]
    public IActionResult Feed() => View();
}
