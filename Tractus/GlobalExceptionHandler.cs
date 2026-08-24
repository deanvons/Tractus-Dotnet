using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Tractus;

/* One class, one job: catch what the service layer throws and translate it into a
 * consistent HTTP response, in one place, instead of every controller action needing
 * its own try/catch. IExceptionHandler is the built-in ASP.NET Core 8+ hook for this —
 * registered via AddExceptionHandler<GlobalExceptionHandler>() and app.UseExceptionHandler()
 * in Program.cs.
 *
 * The mapping is deliberately narrow: the service layer's own exception vocabulary.
 * InvalidOperationException is what every "not found" check in ExerciseService/
 * SessionService throws (see UpdateCategoryAsync, AddEntryToSessionAsync, and friends).
 * ArgumentException is what the blank-input checks in ExerciseService throw. Anything
 * else falls through as an unhandled 500 — see Challenge 4 in the phase-08 README for
 * why that narrowness is a deliberate trade-off, not an oversight. */
public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            InvalidOperationException => (StatusCodes.Status404NotFound, "Not Found"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Bad Request"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred"),
        };

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
            },
            cancellationToken);

        // true = handled; ASP.NET Core stops looking for another handler.
        return true;
    }
}
