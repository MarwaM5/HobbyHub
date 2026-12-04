using Hobby_Hub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
public class PagesController : Controller
{
    [HttpGet("/admin/dashboard/dashboard.html")]
    public IActionResult Dashboard() => View();

    [HttpGet("/admin/catalog/catalog.html")]
    public IActionResult Catalog() => View();

    [HttpGet("/admin/activities/activities.html")]
    public IActionResult Activities() => View();

    [HttpGet("/admin/communities/communities.html")]
    public IActionResult Communities() => View();

    [HttpGet("/admin/payments/payments.html")]
    public IActionResult Payments() => View();

    [HttpGet("/admin/settings/settings.html")]
    public IActionResult Settings() => View();
}
