using Hobby_Hub.Models;
using Hobby_Hub.Services.Activities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hobby_Hub.Controllers;

// Answers the map of the new activity form.
[Authorize(Roles = AccountRoles.Organizer)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[EnableRateLimiting("Places")]
public class OrganizerPlacesController(PlaceSearchService places) : Controller
{
    [HttpGet("/organizer/places")]
    public async Task<IActionResult> Find(string? text, bool pressedSearch, string? language)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000) return BadRequest();
        return Json(await places.FindAsync(text, pressedSearch, Language(language)));
    }

    [HttpGet("/organizer/places/at")]
    public async Task<IActionResult> At(decimal latitude, decimal longitude, string? language) =>
        ModelState.IsValid ? Json(await places.AtAsync(latitude, longitude, Language(language))) : BadRequest();

    private static string Language(string? language) => language == "ar" ? "ar" : "en";
}
