using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

[Authorize(Roles = AccountRoles.User)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CliqCheckoutController(CliqCheckoutService checkout, PayPalCheckoutService payPal, IWebHostEnvironment environment,
    IConfiguration configuration, ActivityPreviewClock previewClock) : Controller
{
    [HttpPost("/pages/classes/checkout/{id:int}/cliq")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id, CancellationToken token)
    {
        var minutes = configuration.GetValue<int>("CliqSandbox:TestHoldMinutes");
        if (!environment.IsDevelopment() || minutes <= 0) return NotFound();

        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null) return Forbid();
        try
        {
            if (await payPal.HasTakenMoneyAsync(id, accountId))
                return Json(new CliqCheckoutStatus("review", "PayPal already took this payment. Choose PayPal to finish your booking."));
        }
        catch (PayPalException)
        {
            return Json(new CliqCheckoutStatus("review", "We can’t check your PayPal payment now. Try again in a moment, so you don’t pay twice."));
        }
        var useLocalDemo = configuration.GetValue<bool>("CliqSandbox:UseLocalDemo");
        return Json(await checkout.StartAsync(id, accountId, TimeSpan.FromMinutes(minutes), token,
            useLocalDemo, useLocalDemo ? previewClock.UtcNow : null));
    }

    [HttpGet("/pages/classes/checkout/{id:int}/cliq")]
    public async Task<IActionResult> Status(int id, CancellationToken token)
    {
        if (!environment.IsDevelopment()) return NotFound();
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null) return Forbid();
        return Json(await checkout.CheckAsync(id, accountId, token,
            configuration.GetValue<bool>("CliqSandbox:UseLocalDemo"), CanSimulatePayment));
    }

    [HttpPost("/pages/classes/checkout/{id:int}/cliq/simulate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Simulate(int id, CancellationToken token)
    {
        if (!CanSimulatePayment) return NotFound();
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (accountId is null) return Forbid();
        return Json(await checkout.SimulateApprovalAsync(id, accountId, token));
    }

    private bool CanSimulatePayment => environment.IsDevelopment() &&
        configuration.GetValue<bool>("CliqSandbox:EnablePaymentSimulation");
}
