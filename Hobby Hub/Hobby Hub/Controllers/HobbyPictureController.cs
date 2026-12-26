using Hobby_Hub.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hobby_Hub.Controllers;

// The painted hobbies are static files, and those are served first. A hobby that the administrator added has no
// painting, so the same address answers with the homepage picture the administrator chose for it.
public class HobbyPictureController(ApplicationDbContext database) : Controller
{
    private const string AnyPicture = "/animation/assets/featured-weekend.webp";

    [HttpGet("/animation/assets/hobbies/{slug}.webp")]
    [HttpGet("/animation/assets/hobbies/small/{slug}.webp")]
    public async Task<IActionResult> Picture(string slug, CancellationToken token)
    {
        var picture = await database.Hobbies.Where(hobby => hobby.Slug == slug)
            .Select(hobby => hobby.HomeImagePath).FirstOrDefaultAsync(token);
        return LocalRedirect(string.IsNullOrEmpty(picture) ? AnyPicture : picture);
    }
}
