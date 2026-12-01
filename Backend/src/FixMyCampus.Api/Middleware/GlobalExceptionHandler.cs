using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            KeyNotFoundException ex => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                ex.Message),

            ArgumentException ex => (
                StatusCodes.Status400BadRequest,
                "Invalid Request Parameter",
                ex.Message),

            InvalidOperationException ex => (
                StatusCodes.Status400BadRequest,
                "Invalid Workflow Operation",
                ex.Message),

            UnauthorizedAccessException ex => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                ex.Message),

            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected server error occurred",
                "An unexpected error occurred while processing your request.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
        }
        else
        {
            logger.LogWarning("Handled domain/application exception ({Title}): {Message}", title, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}

