using Hobby_Hub.Services.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize]
public class MemberController(MemberOverviewService overview) : Controller
{
    [HttpGet("/pages/dashboard/dashboard.html")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));

    [HttpGet("/pages/profile/profile.html")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken) => View(await overview.GetAsync(User, cancellationToken));
}
