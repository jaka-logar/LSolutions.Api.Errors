using LSolutions.Api.Errors.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace LSolutions.Api.Errors;

/// <summary>
///     Registration of the unified error handling.
/// </summary>
public static class ApiErrorsServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the unified error handling: the exception handler, the 401/403 body, the FluentValidation
    ///     filter, the model-binding error factory and the writer they share. Pair it with
    ///     <see cref="ApiErrorsApplicationBuilderExtensions.UseApiErrors" />.
    /// </summary>
    /// <remarks>
    ///     <list type="bullet">
    ///         <item>Requires <c>AddControllers().AddNewtonsoftJson(...)</c>: error bodies use the same settings.</item>
    ///         <item>Register FluentValidation validators as <c>IValidator&lt;T&gt;</c> (e.g. <c>AddValidatorsFromAssemblyContaining</c>).</item>
    ///         <item>
    ///             Turns off the implicit <c>[Required]</c> on non-nullable reference types, so FluentValidation is
    ///             the only validation and its codes reach the client.
    ///         </item>
    ///         <item>
    ///             Turns off MVC's own <c>ProblemDetails</c> for client errors, so those responses get an
    ///             <see cref="ApiError" /> from the status code pages instead.
    ///         </item>
    ///     </list>
    /// </remarks>
    public static IServiceCollection AddApiErrors(this IServiceCollection services,
        Action<ApiErrorsOptions>? configure = null)
    {
        OptionsBuilder<ApiErrorsOptions> options = services.AddOptions<ApiErrorsOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton<ApiErrorWriter>();

        // UseExceptionHandler() without a path needs the problem details service registered.
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiErrorExceptionHandler>();

        // Replace, not TryAdd: AddAuthorization may already have registered the default handler.
        services.Replace(ServiceDescriptor
            .Singleton<IAuthorizationMiddlewareResultHandler, ApiErrorAuthorizationResultHandler>());

        services.Configure<MvcOptions>(mvc =>
        {
            mvc.Filters.Add<ValidationProblemFilter>();
            mvc.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        });

        services.Configure<ApiBehaviorOptions>(behavior =>
        {
            behavior.InvalidModelStateResponseFactory = ModelStateErrorFactory.Create;
            behavior.SuppressMapClientErrors = true;
        });

        return services;
    }
}
