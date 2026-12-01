using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace FixMyCampus.Api.Middleware;

public class MustChangePasswordMiddleware(RequestDelegate next)
{
    private static readonly string[] AllowedPaths =
    [
        "/api/auth/change-password",
        "/api/auth/logout",
        "/api/auth/revoke",
        "/api/auth/cookie/csrf",
        "/api/auth/cookie/login",
        "/api/auth/cookie/refresh",
        "/api/auth/cookie/logout",
        "/api/auth/cookie/session"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var mustChange = context.User.FindFirst("must_change_pwd")?.Value;

            bool isAllowed = AllowedPaths.Any(p =>
                context.Request.Path.StartsWithSegments(
                    p,
                    StringComparison.OrdinalIgnoreCase));

            if (mustChange == "true" && !isAllowed)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    error   = "password_change_required",
                    message = "You must change your password before accessing this resource."
                });
                return;
            }
        }

        await next(context);
    }
}
