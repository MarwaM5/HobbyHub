using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BookingPaymentsController(OrganizerSettlementService settlements) : Controller
{
    [HttpGet("/admin/booking-payments")]
    public async Task<IActionResult> Index(CancellationToken token) => Json(await settlements.ReadAsync(token));

    [HttpPost("/admin/booking-payments/{activityId:int}/settle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Settle(int activityId, [FromBody] SettlementTransfer? form, CancellationToken token)
    {
        if (form is null || !ModelState.IsValid) return BadRequest(new { message = "Enter the transfer details." });
        var error = await settlements.RecordAsync(activityId, User.FindFirstValue(ClaimTypes.NameIdentifier), form, token);
        return error is null ? NoContent() : Conflict(new { message = error });
    }
}
