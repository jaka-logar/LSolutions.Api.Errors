using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace LSolutions.Api.Errors;

/// <summary>
///     Writes an <see cref="ApiError" /> to the response. Every error path goes through here, so every error
///     body has the same media type, the same serializer and the same settings as the controllers' responses.
/// </summary>
public sealed class ApiErrorWriter(
    IOptions<MvcNewtonsoftJsonOptions> jsonOptions,
    IOptions<ApiErrorsOptions> options)
{
    /// <summary>
    ///     Fills in <see cref="ApiError.Type" /> and <see cref="ApiError.TraceId" /> when missing, sets the status
    ///     and <c>application/problem+json</c>, and writes the body.
    /// </summary>
    /// <remarks>
    ///     <paramref name="error" /> itself is not changed: the missing members are filled in on a copy, so an
    ///     instance that is reused across requests never carries one request's <c>traceId</c> into the next.
    /// </remarks>
    public async Task WriteAsync(HttpContext httpContext, ApiError error, CancellationToken cancellationToken = default)
    {
        ApiError body = new()
        {
            Type = error.Type ?? options.Value.TypeUri(error.Code),
            Title = error.Title,
            Status = error.Status,
            Code = error.Code,
            Args = error.Args,
            Errors = error.Errors,
            TraceId = error.TraceId ?? ApiErrorFactory.TraceIdOf(httpContext),
            Extensions = error.Extensions
        };

        string json = JsonConvert.SerializeObject(body, jsonOptions.Value.SerializerSettings);

        httpContext.Response.StatusCode = error.Status;
        httpContext.Response.ContentType = $"{ApiErrorFactory.ContentType}; charset=utf-8";
        await httpContext.Response.WriteAsync(json, cancellationToken);
    }
}
