using Hobby_Hub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace Hobby_Hub.Services.Accounts;

public class TemporaryPasswordMiddleware(RequestDelegate next)
{
    public const string ChangePasswordPath = "/pages/login/change-password";

    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> users)
    {
        var path = context.Request.Path;
        if (context.User.Identity?.IsAuthenticated == true &&
            path != ChangePasswordPath && path != "/pages/login/logout" &&
            context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)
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
