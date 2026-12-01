using FixMyCampus.Api.Security;
using Microsoft.AspNetCore.Antiforgery;

namespace FixMyCampus.Api.Middleware;

public sealed class CookieAntiforgeryMiddleware(
    RequestDelegate next,
    IAntiforgery antiforgery)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var isHubEndpoint = context.Request.Path.StartsWithSegments(
            "/hubs",
            StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments(
            "/api/hubs",
            StringComparison.OrdinalIgnoreCase);

        var isCookieAuthEndpoint = context.Request.Path.StartsWithSegments(
            "/api/auth/cookie",
            StringComparison.OrdinalIgnoreCase);
        var hasCookieSession = context.Request.Cookies.ContainsKey(
            AuthCookieDefaults.AccessTokenName);

        if (!IsSafeMethod(context.Request.Method) &&
            !isHubEndpoint &&
            (isCookieAuthEndpoint || hasCookieSession))
        {
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Antiforgery validation failed.",
                    status = StatusCodes.Status400BadRequest
                });
                return;
            }
        }

        await next(context);
    }

    private static bool IsSafeMethod(string method) =>
        HttpMethods.IsGet(method) ||
        HttpMethods.IsHead(method) ||
        HttpMethods.IsOptions(method) ||
        HttpMethods.IsTrace(method);
}
