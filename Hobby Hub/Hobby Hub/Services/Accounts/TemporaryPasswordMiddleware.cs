using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Hobby_Hub.Services.Accounts;

public class TemporaryPasswordMiddleware(RequestDelegate next)
{
    public const string ChangePasswordPath = "/Account/ChangePassword";

    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> users)
    {
        // The account must change its temporary password first. Only that page and logging out stay open.
        var page = context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>();
        if (context.User.Identity?.IsAuthenticated == true &&
            page is not null && page.ControllerName != "ChangePassword" && page.ActionName != "Logout")
        {
            var user = await users.GetUserAsync(context.User);
            if (user?.MustChangePassword == true)
            {
                context.Response.Redirect(ChangePasswordPath);
                return;
            }
        }

        await next(context);
    }
}
