using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Hobby_Hub.Services.Activities;

public class ActivityPreviewClock(IWebHostEnvironment environment, IHttpContextAccessor accessor,
    IDataProtectionProvider protection)
{
    private const string CookieName = "HobbyHub.ActivityPreview";
    private readonly IDataProtector protector = protection.CreateProtector("HobbyHub.ActivityPreviewClock");

    public bool CanPreview => environment.IsDevelopment() && accessor.HttpContext?.Request.Host.Host
        is "localhost" or "127.0.0.1" or "[::1]";

    // True while a chosen demo time replaces the real one.
    public bool IsPreviewing => CanPreview && accessor.HttpContext!.Request.Cookies.ContainsKey(CookieName);

    public DateTime UtcNow
    {
        get
        {
            if (!CanPreview || accessor.HttpContext?.Request.Cookies[CookieName] is not { } cookie)
                return DateTime.UtcNow;

            try
            {
                var value = protector.Unprotect(cookie);
                return DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind,
                    out var time) ? time : DateTime.UtcNow;
            }
            catch (CryptographicException)
            {
                return DateTime.UtcNow;
            }
        }
    }

    public void Set(DateTime? ammanTime)
    {
        var context = accessor.HttpContext!;
        var options = new CookieOptions
        {
            HttpOnly = true, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Strict, Path = "/"
        };
        if (ammanTime is null)
        {
            context.Response.Cookies.Delete(CookieName, options);
            return;
        }

        var utc = ActivitySubmissionRules.ToUtc(ammanTime.Value);
        context.Response.Cookies.Append(CookieName, protector.Protect(utc.ToString("O", CultureInfo.InvariantCulture)), options);
    }
}
