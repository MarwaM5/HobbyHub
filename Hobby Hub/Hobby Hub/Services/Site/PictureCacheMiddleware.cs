namespace Hobby_Hub.Services.Site;

// Without this, the browser asks for every picture again on every page.
// It runs before the login check, because the login cookie turns the cache off for everything after it.
// "private" means only the visitor's own browser keeps the picture, never a server in between.
public class PictureCacheMiddleware(RequestDelegate next)
{
    private const string OneDay = "private, max-age=86400";
    private const string AskFirst = "private, no-cache";
    private static readonly string[] PictureTypes = [".webp", ".jpg", ".png", ".woff2"];

    public Task InvokeAsync(HttpContext context)
    {
        var rule = RuleFor(context.Request.Path);
        if (rule is not null)
        {
            context.Response.OnStarting(() =>
            {
                if (context.Response.StatusCode is 200 or 304) context.Response.Headers.CacheControl = rule;
                return Task.CompletedTask;
            });
        }
        return next(context);
    }

    // Style sheets, scripts and pages have no rule, so a change in them shows immediately.
    private static string? RuleFor(PathString path)
    {
        // A profile photo keeps its address when it changes, so the browser asks whether it is still the same.
        if (path.StartsWithSegments("/pages/profile/photo") || path.StartsWithSegments("/admin/users/photos")) return AskFirst;
        // Photos and faces in a community: the browser asks each time, and the server checks the membership again.
        if (path.StartsWithSegments("/communities") && (path.Value!.EndsWith("/photo") || path.Value.Contains("/avatars/"))) return AskFirst;
        // A new activity picture always gets a new address.
        if (path.StartsWithSegments("/activity-covers")) return OneDay;
        return PictureTypes.Contains(Path.GetExtension(path.Value)) ? OneDay : null;
    }
}
