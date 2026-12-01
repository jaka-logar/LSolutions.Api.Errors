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
    public async Task WriteAsync(HttpContext httpContext, ApiError error, CancellationToken cancellationToken = default)
    {
        error.Type ??= options.Value.TypeUri(error.Code);
        error.TraceId ??= ApiErrorFactory.TraceIdOf(httpContext);

        string json = JsonConvert.SerializeObject(error, jsonOptions.Value.SerializerSettings);

        httpContext.Response.StatusCode = error.Status;
        httpContext.Response.ContentType = $"{ApiErrorFactory.ContentType}; charset=utf-8";
        await httpContext.Response.WriteAsync(json, cancellationToken);
    }
}
