using LSolutions.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Maps every unhandled exception to an <see cref="ApiError" />. Only the code and args of an
///     <see cref="AppException" /> reach the client; exception messages, inner exceptions and stack traces only go
///     to the log.
/// </summary>
internal sealed class ApiErrorExceptionHandler(
    ApiErrorWriter writer,
    ILogger<ApiErrorExceptionHandler> logger) : IExceptionHandler
{
    /// <summary>
    ///     Non-standard status (as in nginx) for a request the client gave up on.
    /// </summary>
    private const int ClientClosedRequest = 499;

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        // The client is gone: nothing to write, and not a server fault.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request aborted by the client");
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        ApiError error = Map(exception);

        if (error.Status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Request failed with {Status} ({Code})", error.Status, error.Code);
        }
        else
        {
            logger.LogWarning(exception, "Request failed with {Status} ({Code})", error.Status, error.Code);
        }

        await writer.WriteAsync(httpContext, error, cancellationToken);
        return true;
    }

    internal static ApiError Map(Exception exception)
    {
        return exception switch
        {
            AppException appException => ApiErrorFactory.FromException(appException),

            // Unhandled outbound calls (another service, an identity provider, ...).
            HttpRequestException => ApiErrorFactory.Create(StatusCodes.Status502BadGateway,
                CommonErrorCodes.UpstreamUnavailable),

            // Kestrel/hosting rejections, e.g. a request body over the size limit (413).
            BadHttpRequestException badRequest => ApiErrorFactory.Create(badRequest.StatusCode,
                ApiErrorFactory.CodeForStatus(badRequest.StatusCode)),

            _ => ApiErrorFactory.Create(StatusCodes.Status500InternalServerError, CommonErrorCodes.Unexpected)
        };
    }
}
