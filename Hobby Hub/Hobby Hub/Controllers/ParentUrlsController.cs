using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

// Addresses are like folders: the list first, then the number of one item.
// When a visitor removes the end of an address that has no page of its own, these open the list it belongs to.
public class ParentUrlsController : Controller
{
    [HttpGet("/Account")]
    public IActionResult Account() => RedirectToAction("Login", "Account");

    [HttpGet("/Classes/Details")]
    [HttpGet("/Classes/Checkout")]
    [HttpGet("/Classes/LiveSession")]
    public IActionResult Classes() => RedirectToAction("Browse", "Classes");

    [HttpGet("/Communities/Feed")]
    public IActionResult Communities() => RedirectToAction("Browse", "Communities");

    [HttpGet("/Discovery")]
    public IActionResult Discovery() => RedirectToAction("Discover", "Public");

    [HttpGet("/Journey/Goal")]
    public IActionResult Goals() => RedirectToAction("MyJourney", "Journey");

    [HttpGet("/Member")]
    public IActionResult Member() => RedirectToAction("Dashboard", "Member");

    [HttpGet("/Member/Receipt")]
    public IActionResult Bookings() => RedirectToAction("Profile", "Member", null, "myEnrollments");

    [HttpGet("/organizer/requests")]
    public IActionResult OrganizerActivities() => RedirectToAction("Activities", "Organizer");

    [HttpGet("/organizer/invoices")]
    [HttpGet("/organizer/statements")]
    public IActionResult OrganizerPayments() => RedirectToAction("Payments", "Organizer");

    [HttpGet("/admin")]
    public IActionResult Admin() => RedirectToAction("Dashboard", "Pages", new { area = "Admin" });

    [HttpGet("/admin/payments/payout")]
    [HttpGet("/admin/invoices")]
    [HttpGet("/admin/invoices/{kind:regex(^(fee|payout|booking)$)}")]
    public IActionResult AdminPayments() => RedirectToAction("Payments", "Pages", new { area = "Admin" });
}
