using Microsoft.AspNetCore.Diagnostics;

namespace QuranCircles.Api.Errors;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
        }
        else
        {
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            // Exception messages can contain request values or database details.
            logger.LogError("Unhandled {ExceptionType}. TraceId: {TraceId}",
                exception.GetType().Name, ApiProblemDetails.TraceId(httpContext));
        }

        await ApiProblemDetails.WriteAsync(httpContext);
        return true;
    }
}
