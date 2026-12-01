using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace LSolutions.Api.Errors;

/// <summary>
///     An MVC result that writes an <see cref="ApiError" /> through <see cref="ApiErrorWriter" />. Return it from
///     an action or filter when throwing isn't an option.
/// </summary>
/// <remarks>
///     Deliberately not an <c>ObjectResult</c>: a <c>[Produces("application/json")]</c> on a controller rewrites
///     the content type of every <c>ObjectResult</c>, which would turn errors into <c>application/json</c>.
/// </remarks>
public sealed class ApiErrorResult(ApiError error) : IActionResult
{
    /// <summary>
    ///     The error body.
    /// </summary>
    public ApiError Error { get; } = error;

    /// <inheritdoc />
    public Task ExecuteResultAsync(ActionContext context)
    {
        ApiErrorWriter writer = context.HttpContext.RequestServices.GetRequiredService<ApiErrorWriter>();
        return writer.WriteAsync(context.HttpContext, Error, context.HttpContext.RequestAborted);
    }
}
