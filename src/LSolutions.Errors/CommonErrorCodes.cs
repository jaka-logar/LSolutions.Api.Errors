namespace LSolutions.Errors;

/// <summary>
///     Error codes shared by every API. Project-specific codes live in the project, following the same
///     <c>area.reason</c> pattern.
/// </summary>
public static class CommonErrorCodes
{
    /// <summary>
    ///     The request is malformed, or failed for a client-side reason without a more specific code (400).
    /// </summary>
    public const string BadRequest = "common.bad_request";

    /// <summary>
    ///     One or more fields failed validation; details are in <c>errors</c> (400).
    /// </summary>
    public const string ValidationFailed = "common.validation_failed";

    /// <summary>
    ///     Missing, invalid or expired credentials (401).
    /// </summary>
    public const string Unauthorized = "common.unauthorized";

    /// <summary>
    ///     Authenticated, but not allowed (403).
    /// </summary>
    public const string Forbidden = "common.forbidden";

    /// <summary>
    ///     The resource or route doesn't exist (404).
    /// </summary>
    public const string NotFound = "common.not_found";

    /// <summary>
    ///     The route exists, but not for this HTTP method (405).
    /// </summary>
    public const string MethodNotAllowed = "common.method_not_allowed";

    /// <summary>
    ///     The request body is too large (413).
    /// </summary>
    public const string PayloadTooLarge = "common.payload_too_large";

    /// <summary>
    ///     The request body's content type isn't accepted (415).
    /// </summary>
    public const string UnsupportedMediaType = "common.unsupported_media_type";

    /// <summary>
    ///     The client sent too many requests and should retry later (429).
    /// </summary>
    public const string TooManyRequests = "common.too_many_requests";

    /// <summary>
    ///     An unexpected server error (500).
    /// </summary>
    public const string Unexpected = "common.unexpected";

    /// <summary>
    ///     An upstream dependency failed or was unreachable (502).
    /// </summary>
    public const string UpstreamUnavailable = "common.upstream_unavailable";

    /// <summary>
    ///     The service can't handle the request right now, e.g. it is overloaded or rejecting requests (503).
    /// </summary>
    public const string ServiceUnavailable = "common.service_unavailable";
}
