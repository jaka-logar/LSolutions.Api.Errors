namespace LSolutions.Api.Errors;

/// <summary>
///     Options for <see cref="ApiErrorsServiceCollectionExtensions.AddApiErrors" />.
/// </summary>
public sealed class ApiErrorsOptions
{
    /// <summary>
    ///     Base of the <c>type</c> URI, e.g. <c>https://myapi/errors/</c> gives
    ///     <c>https://myapi/errors/common.not_found</c>. When <c>null</c>, <c>type</c> is <c>about:blank</c>.
    /// </summary>
    public string? TypeUriBase { get; set; }

    internal string TypeUri(string code)
    {
        return string.IsNullOrWhiteSpace(TypeUriBase)
            ? "about:blank"
            : $"{TypeUriBase.TrimEnd('/')}/{code}";
    }
}
