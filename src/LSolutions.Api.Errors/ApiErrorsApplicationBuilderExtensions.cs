using LSolutions.Api.Errors.Infrastructure;
using Microsoft.AspNetCore.Builder;

namespace LSolutions.Api.Errors;

/// <summary>
///     Middleware of the unified error handling.
/// </summary>
public static class ApiErrorsApplicationBuilderExtensions
{
    /// <summary>
    ///     Adds the exception handler and the status code pages that write <see cref="ApiError" /> bodies. Call it
    ///     first in the pipeline, before routing, authentication and authorization, in every environment.
    /// </summary>
    public static IApplicationBuilder UseApiErrors(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(ApiErrorStatusCodePages.WriteAsync);

        return app;
    }
}
