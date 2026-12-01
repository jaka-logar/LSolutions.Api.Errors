using Newtonsoft.Json;

namespace LSolutions.Api.Errors;

/// <summary>
///     The one error body every failure returns, served as <c>application/problem+json</c>: RFC 9457
///     (<c>type</c>, <c>title</c>, <c>status</c>) plus a stable <c>code</c> the client translates, <c>args</c> for
///     interpolation, per-field <c>errors</c> and a <c>traceId</c>.
/// </summary>
/// <remarks>
///     Member names and null handling are fixed by attributes, so the shape doesn't depend on the host's
///     serializer settings. Absent members are left out, never written as <c>null</c>.
/// </remarks>
public sealed class ApiError
{
    /// <summary>
    ///     URI identifying the error type, built from <see cref="Code" /> and
    ///     <see cref="ApiErrorsOptions.TypeUriBase" /> when the error is written.
    /// </summary>
    [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
    public string? Type { get; set; }

    /// <summary>
    ///     Generic, non-translated HTTP reason phrase (e.g. <c>Not Found</c>).
    /// </summary>
    [JsonProperty("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    ///     HTTP status code.
    /// </summary>
    [JsonProperty("status")]
    public int Status { get; set; }

    /// <summary>
    ///     Stable, machine-readable code the client translates; the single source of the displayed text.
    /// </summary>
    [JsonProperty("code")]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    ///     Interpolation values for the translated message (e.g. <c>{ "name": "Sokol" }</c>).
    /// </summary>
    [JsonProperty("args", NullValueHandling = NullValueHandling.Ignore)]
    public IReadOnlyDictionary<string, object?>? Args { get; set; }

    /// <summary>
    ///     Per-field validation errors, keyed by the camel-cased field path. Only for validation failures.
    /// </summary>
    [JsonProperty("errors", NullValueHandling = NullValueHandling.Ignore)]
    public IReadOnlyDictionary<string, IReadOnlyList<ApiFieldError>>? Errors { get; set; }

    /// <summary>
    ///     Correlation id for matching the response to server logs. Filled in when the error is written.
    /// </summary>
    [JsonProperty("traceId", NullValueHandling = NullValueHandling.Ignore)]
    public string? TraceId { get; set; }

    /// <summary>
    ///     Project-specific extra members, written at the top level of the body (e.g. <c>importErrors</c>). Keys are
    ///     written as given, so use camelCase.
    /// </summary>
    [JsonExtensionData]
    public IDictionary<string, object?>? Extensions { get; set; }
}

/// <summary>
///     One failed check on one field.
/// </summary>
public sealed class ApiFieldError
{
    /// <summary>
    ///     Machine-readable validation code the client translates (the FluentValidation error code, e.g.
    ///     <c>NotEmptyValidator</c>, or <c>invalid</c> for a value that couldn't be read).
    /// </summary>
    [JsonProperty("code")]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    ///     Interpolation values for the field message (e.g. <c>{ "maxLength": 200 }</c>).
    /// </summary>
    [JsonProperty("args", NullValueHandling = NullValueHandling.Ignore)]
    public IReadOnlyDictionary<string, object?>? Args { get; set; }
}
