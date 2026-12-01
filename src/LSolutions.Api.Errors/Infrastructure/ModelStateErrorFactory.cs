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

    /// <summary>
    ///     Field key for a failure that belongs to no field (e.g. the whole body is malformed or missing).
    /// </summary>
    internal const string RequestField = "request";

    public static IActionResult Create(ActionContext context)
    {
        Dictionary<string, IReadOnlyList<ApiFieldError>> errors = new(StringComparer.OrdinalIgnoreCase);

        foreach ((string key, ModelStateEntry entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0)
            {
                continue;
            }

            string field = Naming.ToCamelCase(NormalizeKey(key));
            errors[field] = [new ApiFieldError { Code = BindingErrorCode }];
        }

        return new ApiErrorResult(ApiErrorFactory.Create(
            StatusCodes.Status400BadRequest, CommonErrorCodes.ValidationFailed, errors: errors));
    }

    /// <summary>
    ///     JSON input errors are keyed by a JSON path (<c>$.name</c>, <c>$</c>); body-level errors by an empty key.
    /// </summary>
    private static string NormalizeKey(string key)
    {
        string field = key.StartsWith('$') ? key.TrimStart('$').TrimStart('.') : key;
        return string.IsNullOrEmpty(field) ? RequestField : field;
    }
}
