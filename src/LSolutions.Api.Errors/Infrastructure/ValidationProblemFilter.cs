using FluentValidation;
using FluentValidation.Results;
using LSolutions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Runs the registered FluentValidation validator for each action argument and, on failure, ends the request
///     with a 400 <c>common.validation_failed</c> <see cref="ApiError" />. Each field error carries the
///     FluentValidation error code plus its placeholder values as <c>args</c>.
/// </summary>
internal sealed class ValidationProblemFilter : IAsyncActionFilter
{
    /// <summary>
    ///     Placeholders that are noise or may echo user input; never sent as <c>args</c>.
    /// </summary>
    private static readonly HashSet<string> IgnoredPlaceholders =
        new(StringComparer.OrdinalIgnoreCase) { "PropertyName", "PropertyValue", "PropertyPath", "CollectionIndex" };

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        Dictionary<string, List<ApiFieldError>> errors = new(StringComparer.OrdinalIgnoreCase);

        foreach (object? argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            Type validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            ValidationResult result = await validator.ValidateAsync(
                new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

            foreach (ValidationFailure failure in result.Errors)
            {
                // A rule on the whole request has no property name; its failure goes under the request key.
                string field = FieldKey.For(failure.PropertyName);

                if (!errors.TryGetValue(field, out List<ApiFieldError>? fieldErrors))
                {
                    fieldErrors = [];
                    errors[field] = fieldErrors;
                }

                fieldErrors.Add(new ApiFieldError { Code = failure.ErrorCode, Args = ExtractArgs(failure) });
            }
        }

        if (errors.Count > 0)
        {
            context.Result = new ApiErrorResult(ApiErrorFactory.Create(
                StatusCodes.Status400BadRequest,
                CommonErrorCodes.ValidationFailed,
                errors: errors.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<ApiFieldError>)pair.Value)));
            return;
        }

        await next();
    }

    private static IReadOnlyDictionary<string, object?>? ExtractArgs(ValidationFailure failure)
    {
        if (failure.FormattedMessagePlaceholderValues is not { Count: > 0 } placeholders)
        {
            return null;
        }

        Dictionary<string, object?> args = placeholders
            .Where(pair => !IgnoredPlaceholders.Contains(pair.Key) && pair.Value is not null)
            .ToDictionary(
                pair => Naming.ToCamelCase(pair.Key),
                pair => (object?)(pair.Value is Enum enumValue ? enumValue.ToString() : pair.Value));

        return args.Count > 0 ? args : null;
    }
}
