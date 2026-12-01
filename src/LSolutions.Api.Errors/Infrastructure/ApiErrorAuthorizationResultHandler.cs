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

        if (authorizeResult.Challenged)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, CommonErrorCodes.Unauthorized);
        }
        else if (authorizeResult.Forbidden)
        {
            await WriteAsync(context, StatusCodes.Status403Forbidden, CommonErrorCodes.Forbidden);
        }
    }

    private Task WriteAsync(HttpContext context, int status, string code)
    {
        return writer.WriteAsync(context, ApiErrorFactory.Create(status, code), context.RequestAborted);
    }
}
