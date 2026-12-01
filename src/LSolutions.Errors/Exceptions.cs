namespace LSolutions.Errors;

/// <summary>
///     The request is invalid for a reason outside per-field validation (e.g. it references a related resource
///     that doesn't exist). HTTP 400.
/// </summary>
/// <param name="code">Stable error code.</param>
/// <param name="args">Optional interpolation values (anonymous object or dictionary).</param>
public sealed class BadRequestException(string code, object? args = null)
    : AppException(400, code, args);

/// <summary>
///     The caller is authenticated but may not perform the action. HTTP 403.
/// </summary>
/// <param name="code">Stable error code.</param>
/// <param name="args">Optional interpolation values (anonymous object or dictionary).</param>
public sealed class ForbiddenAppException(string code, object? args = null)
    : AppException(403, code, args);

/// <summary>
///     A requested resource was not found. HTTP 404.
/// </summary>
/// <param name="code">Stable error code.</param>
/// <param name="args">Optional interpolation values (anonymous object or dictionary).</param>
public sealed class NotFoundException(string code, object? args = null)
    : AppException(404, code, args);

/// <summary>
///     The request conflicts with the current state of a resource. HTTP 409.
/// </summary>
/// <param name="code">Stable error code.</param>
/// <param name="args">Optional interpolation values (anonymous object or dictionary).</param>
public sealed class ConflictException(string code, object? args = null)
    : AppException(409, code, args);

/// <summary>
///     An upstream dependency failed or was unreachable. HTTP 502. Pass the technical failure as
///     <paramref name="innerException" />: it is logged, never sent to the client.
/// </summary>
/// <param name="code">Stable error code.</param>
/// <param name="args">Optional interpolation values (anonymous object or dictionary).</param>
/// <param name="innerException">The upstream failure.</param>
public sealed class UpstreamServiceException(string code, object? args = null, Exception? innerException = null)
    : AppException(502, code, args, innerException);
