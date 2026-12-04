using System.Diagnostics;
using LSolutions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace LSolutions.Api.Errors;

/// <summary>
///     Builds <see cref="ApiError" /> bodies the same way on every path.
/// </summary>
public static class ApiErrorFactory
{
    /// <summary>
    ///     Media type of every error response (RFC 9457).
    /// </summary>
    public const string ContentType = "application/problem+json";

    /// <summary>
    ///     Creates an error body. <see cref="ApiError.Type" /> and <see cref="ApiError.TraceId" /> are filled in by
    ///     <see cref="ApiErrorWriter" />.
    /// </summary>
    /// <param name="status">HTTP status code.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="args">Optional interpolation values; an empty dictionary is left out.</param>
    /// <param name="errors">Optional per-field errors; an empty dictionary is left out.</param>
    public static ApiError Create(
        int status,
        string code,
        IReadOnlyDictionary<string, object?>? args = null,
        IReadOnlyDictionary<string, IReadOnlyList<ApiFieldError>>? errors = null)
    {
        return new ApiError
        {
            Title = ReasonPhrases.GetReasonPhrase(status),
            Status = status,
            Code = code,
            Args = args is { Count: > 0 } ? args : null,
            Errors = errors is { Count: > 0 } ? errors : null
        };
    }

    /// <summary>
    ///     Creates the error body for a thrown <see cref="AppException" />.
    /// </summary>
    public static ApiError FromException(AppException exception)
    {
        return Create(exception.StatusCode, exception.Code, exception.Args);
    }

    /// <summary>
    ///     The common code for a bare status code, used when the framework or a middleware ends a request with a
    ///     status and no body (unknown route, 405, 415, ...).
    /// </summary>
    public static string CodeForStatus(int status)
    {
        return status switch
        {
            StatusCodes.Status401Unauthorized => CommonErrorCodes.Unauthorized,
            StatusCodes.Status403Forbidden => CommonErrorCodes.Forbidden,
            StatusCodes.Status404NotFound => CommonErrorCodes.NotFound,
            StatusCodes.Status405MethodNotAllowed => CommonErrorCodes.MethodNotAllowed,
            StatusCodes.Status413PayloadTooLarge => CommonErrorCodes.PayloadTooLarge,
            StatusCodes.Status415UnsupportedMediaType => CommonErrorCodes.UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => CommonErrorCodes.TooManyRequests,
            StatusCodes.Status502BadGateway => CommonErrorCodes.UpstreamUnavailable,
            StatusCodes.Status503ServiceUnavailable => CommonErrorCodes.ServiceUnavailable,
            >= StatusCodes.Status500InternalServerError => CommonErrorCodes.Unexpected,
            _ => CommonErrorCodes.BadRequest
        };
    }

    /// <summary>
    ///     Correlation id of the current request: the W3C activity id, or the ASP.NET Core trace identifier.
    /// </summary>
    public static string TraceIdOf(HttpContext httpContext)
    {
        return Activity.Current?.Id ?? httpContext.TraceIdentifier;
    }
}
