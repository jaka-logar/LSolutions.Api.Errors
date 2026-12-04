using LSolutions.Errors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Gives the 401 and 403 responses of the authorization middleware an <see cref="ApiError" /> body
///     (<c>common.unauthorized</c> / <c>common.forbidden</c>). The default handler runs the scheme's challenge or
///     forbid first, so the status code and the <c>WWW-Authenticate</c> header stay as the scheme sets them.
/// </summary>
/// <remarks>
///     The body is only added to a 401 or 403. A scheme that answers differently, such as a redirect to a login
///     page, keeps its response untouched.
/// </remarks>
internal sealed class ApiErrorAuthorizationResultHandler(ApiErrorWriter writer) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    /// <inheritdoc />
    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);

        if (context.Response.HasStarted)
        {
            return;
        }

        int status = context.Response.StatusCode;

        if (authorizeResult.Challenged && status == StatusCodes.Status401Unauthorized)
        {
            await WriteAsync(context, status, CommonErrorCodes.Unauthorized);
        }
        else if (authorizeResult.Forbidden && status == StatusCodes.Status403Forbidden)
        {
            await WriteAsync(context, status, CommonErrorCodes.Forbidden);
        }
    }

    private Task WriteAsync(HttpContext context, int status, string code)
    {
        return writer.WriteAsync(context, ApiErrorFactory.Create(status, code), context.RequestAborted);
    }
}
