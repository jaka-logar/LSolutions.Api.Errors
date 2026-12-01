using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Gives a bodiless error response (unknown route, 405, 415, a <c>NotFound()</c> result, ...) an
///     <see cref="ApiError" /> body with the common code for its status.
/// </summary>
internal static class ApiErrorStatusCodePages
{
    public static Task WriteAsync(StatusCodeContext context)
    {
        Microsoft.AspNetCore.Http.HttpContext httpContext = context.HttpContext;
        int status = httpContext.Response.StatusCode;

        ApiErrorWriter writer = httpContext.RequestServices.GetRequiredService<ApiErrorWriter>();
        return writer.WriteAsync(httpContext,
            ApiErrorFactory.Create(status, ApiErrorFactory.CodeForStatus(status)),
            httpContext.RequestAborted);
    }
}
