using GdprDataResidency;
using Microsoft.AspNetCore.Diagnostics;

namespace GdprDataResidency.Api;

/// <summary>Turns residency refusals and out-of-range regions into problem details instead of 500s.</summary>
public sealed class ResidencyExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            CrossRegionWriteException => (StatusCodes.Status403Forbidden, "Residency policy refused the write"),
            ArgumentOutOfRangeException => (StatusCodes.Status400BadRequest, "Unknown data region"),
            _ => (0, "")
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message }
        });
    }
}
