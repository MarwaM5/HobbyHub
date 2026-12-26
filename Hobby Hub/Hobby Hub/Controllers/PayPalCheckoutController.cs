using System.Security.Claims;
using Hobby_Hub.Models;
using Hobby_Hub.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hobby_Hub.Controllers;

// The PayPal button of the member checkout. The browser sends no amount: the server reads the price from the database.
[Authorize(Roles = AccountRoles.User)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class PayPalCheckoutController(PayPalCheckoutService checkout, IConfiguration configuration) : Controller
{
    [HttpPost("/pages/classes/checkout/{id:int}/paypal")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        var minutes = configuration.GetValue<int>("CliqSandbox:TestHoldMinutes");
        if (minutes <= 0) return NotFound();
        return Json(await checkout.StartAsync(id, AccountId, TimeSpan.FromMinutes(minutes)));
    }

    [HttpPost("/pages/classes/checkout/{id:int}/paypal/finish")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(int id) => Json(await checkout.FinishAsync(id, AccountId));

    private string AccountId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
