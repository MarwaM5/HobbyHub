using System.Security.Claims;
using Hobby_Hub.Areas.Admin.ViewModels;
using Hobby_Hub.Data;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Hobby_Hub.Services.Site;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Areas.Admin.Controllers;

// Opens the administrator pages. The records of a page come from the controllers beside this one.
[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PagesController(ApplicationDbContext database, WorkspaceActivityService activities,
    WorkspaceStatisticsService statistics, OrganizerSettlementService settlements, InvoicePaperService papers,
    ActivityPreviewClock clock) : Controller
{
    [HttpGet("/admin/dashboard/dashboard.html")]
    public async Task<IActionResult> Dashboard(string? tab, int? request, CancellationToken token)
    {
        // Saved links of the old inbox still open the right page.
        if (request is not null) return Redirect($"/admin/requests/{request}");
        if (tab == "inbox") return Redirect("/admin/requests");

        return View(new AdminDashboard(await activities.ReadAsync(null, token), await statistics.ReadAsync(null, token),
            await settlements.ReadDashboardTotalsAsync(token),
            await database.Organizers.CountAsync(organizer => organizer.IsActive, token),
            await database.ContactMessages.CountAsync(message => message.Status == "New", token)));
    }

    [HttpGet("/admin/requests")]
    public async Task<IActionResult> Requests(string? view, CancellationToken token) =>
        View(new AdminRequestsPage(await activities.ReadAsync(null, token),
            view is "you" or "wait" or "declined" ? view : "all"));

    [HttpGet("/admin/requests/{id:int}")]
    public async Task<IActionResult> RequestDetails(int id, CancellationToken token)
    {
        var row = (await activities.ReadAsync(null, token)).SingleOrDefault(item => item.RequestId == id);
        return row is null ? NotFound() : View("Request", row);
    }

    [HttpGet("/admin/messages")]
    public IActionResult Messages() => View();

    [HttpGet("/admin/activities/activities.html")]
    public async Task<IActionResult> Activities(string? tab, string? view, int? activity, CancellationToken token)
    {
        if (tab == "organizers") return Redirect("/admin/users/users.html?tab=organizers");
        var rows = await activities.ReadAsync(null, token);
        var linked = rows.FirstOrDefault(row => row.ActivityId == activity);
        if (linked is not null) return Redirect($"/admin/requests/{linked.RequestId}");
        return View(new AdminActivitiesPage(rows, view is "open" or "finished" ? view : "all"));
    }

    [HttpGet("/admin/catalog/catalog.html")]
    public IActionResult Catalog() => View();

    [HttpGet("/admin/communities/communities.html")]
    public IActionResult Communities() => View();

    [HttpGet("/admin/payments/payments.html")]
    public IActionResult Payments() => View();

    [HttpGet("/admin/payments/payout/{activityId:int}")]
    public async Task<IActionResult> Payout(int activityId, CancellationToken token)
    {
        ViewData["ActivityId"] = activityId;
        return View(await papers.PayoutStatementAsync(activityId, null, token));
    }

    // The administrator can open every paper, so there is no owner to check.
    [HttpGet("/admin/invoices/{kind:regex(^(fee|payout|booking)$)}/{id:int}")]
    public async Task<IActionResult> Invoice(string kind, int id, CancellationToken token)
    {
        var paper = kind switch
        {
            "fee" => await papers.PublishingInvoiceAsync(id, null, token),
            "payout" => await papers.PayoutStatementAsync(id, null, token),
            _ => await papers.BookingReceiptAsync(id, null, token)
        };
        if (paper is null) return NotFound();
        ViewData["Back"] = "/admin/payments/payments.html?tab=" +
            (kind == "fee" ? "receipts" : kind == "payout" ? "payouts" : "payments");
        return View("~/Views/Shared/InvoicePaper.cshtml", paper);
    }

    [HttpGet("/admin/settings/settings.html")]
    public IActionResult Settings() => View();

    [HttpGet("/admin/prices")]
    public IActionResult Prices() => View();

    [HttpGet("/admin/profile")]
    public async Task<IActionResult> Profile(CancellationToken token)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var profile = await database.UserProfiles.AsNoTracking().Where(row => row.IdentityUserId == accountId)
            .Select(row => new { row.FullName, row.IdentityUser.Email }).SingleOrDefaultAsync(token);
        if (profile is null) return NotFound();
        return View(new AdminProfilePage(profile.FullName, profile.Email ?? "",
            clock.CanPreview ? WorkspaceText.ToAmman(clock.UtcNow) : null, clock.IsPreviewing));
    }

    [HttpPost("/admin/profile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile(string? fullName, CancellationToken token)
    {
        var name = fullName?.Trim() ?? "";
        if (name.Length is < 2 or > 120)
        {
            TempData["ProfileError"] = "Enter a name between 2 and 120 characters.";
            return Redirect("/admin/profile");
        }

        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await database.UserProfiles.Where(row => row.IdentityUserId == accountId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.FullName, name), token);
        TempData["ProfileSaved"] = "Your name was saved.";
        return Redirect("/admin/profile");
    }
}
