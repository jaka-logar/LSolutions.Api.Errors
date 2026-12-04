using LSolutions.Errors;

namespace LSolutions.Api.Errors.Infrastructure;

/// <summary>
///     Builds the keys of <see cref="ApiError.Errors" /> the same way for FluentValidation and model-binding
///     failures.
/// </summary>
internal static class FieldKey
{
    /// <summary>
    ///     Key for a failure that belongs to no field: the whole body is malformed or missing, or a validation
    ///     rule checks the request as a whole.
    /// </summary>
    internal const string Request = "request";

    /// <summary>
    ///     The camel-cased field path, or <see cref="Request" /> when there is none.
    /// </summary>
    public static string For(string? fieldPath)
    {
        return string.IsNullOrEmpty(fieldPath) ? Request : Naming.ToCamelCase(fieldPath);
    }
}
