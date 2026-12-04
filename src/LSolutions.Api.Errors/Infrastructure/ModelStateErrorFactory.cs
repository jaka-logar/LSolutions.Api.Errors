using LSolutions.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Turns model-binding failures (malformed JSON, a value of the wrong type, a missing body) into the same
///     400 <c>common.validation_failed</c> <see cref="ApiError" /> as FluentValidation failures.
/// </summary>
internal static class ModelStateErrorFactory
{
    /// <summary>
    ///     Field code for a value that couldn't be read; binding failures have no FluentValidation code.
    /// </summary>
    internal const string BindingErrorCode = "invalid";

    public static IActionResult Create(ActionContext context)
    {
        Dictionary<string, IReadOnlyList<ApiFieldError>> errors = new(StringComparer.OrdinalIgnoreCase);

        foreach ((string key, ModelStateEntry entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            string field = FieldKey.For(StripJsonPathRoot(key));
            errors[field] = [new ApiFieldError { Code = BindingErrorCode }];
        }

        return new ApiErrorResult(ApiErrorFactory.Create(
            StatusCodes.Status400BadRequest, CommonErrorCodes.ValidationFailed, errors: errors));
    }

    /// <summary>
    ///     JSON input errors are keyed by a JSON path (<c>$.name</c>, <c>$</c>); body-level errors by an empty key.
    ///     Without the path root both end up empty, which <see cref="FieldKey.For" /> maps to the request key.
    /// </summary>
    private static string StripJsonPathRoot(string key)
    {
        return key.StartsWith('$') ? key.TrimStart('$').TrimStart('.') : key;
    }
}
