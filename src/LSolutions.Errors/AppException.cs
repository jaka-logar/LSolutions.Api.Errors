using System.Collections;
using System.Reflection;

namespace LSolutions.Errors;

/// <summary>
///     Base type for errors that reach the client. Carries an HTTP <see cref="StatusCode" />, a stable,
///     machine-readable <see cref="Code" /> and optional <see cref="Args" /> the client interpolates into its
///     own translated message.
/// </summary>
/// <remarks>
///     There is deliberately no free-text message for the client: <see cref="Exception.Message" /> is the code,
///     so nothing internal can leak through it. Put the technical cause in the inner exception; it is logged, never
///     sent. Derive from this type for a status the built-in exceptions don't cover.
/// </remarks>
public abstract class AppException : Exception
{
    /// <summary>
    ///     Constructor.
    /// </summary>
    /// <param name="statusCode">HTTP status of the response (e.g. 404).</param>
    /// <param name="code">Stable error code, e.g. <c>common.not_found</c>.</param>
    /// <param name="args">
    ///     Optional interpolation values: an anonymous object (<c>new { id }</c>) or a dictionary. Keys are
    ///     camel-cased, enum values become their names and null values are dropped.
    /// </param>
    /// <param name="innerException">Optional technical cause; logged, never sent to the client.</param>
    protected AppException(int statusCode, string code, object? args = null, Exception? innerException = null)
        : base(code, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        StatusCode = statusCode;
        Code = code;
        Args = NormalizeArgs(args);
    }

    /// <summary>
    ///     HTTP status of the response.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    ///     Stable, machine-readable error code.
    /// </summary>
    public string Code { get; }

    /// <summary>
    ///     Interpolation values sent to the client as <c>args</c>; <c>null</c> when there are none.
    /// </summary>
    public IReadOnlyDictionary<string, object?>? Args { get; }

    private static IReadOnlyDictionary<string, object?>? NormalizeArgs(object? args)
    {
        if (args is null)
        {
            return null;
        }

        Dictionary<string, object?> result = new(StringComparer.Ordinal);

        foreach ((string key, object? value) in Enumerate(args))
        {
            if (value is null)
            {
                continue;
            }

            result[Naming.ToCamelCase(key)] = value is Enum enumValue ? enumValue.ToString() : value;
        }

        return result.Count > 0 ? result : null;
    }

    private static IEnumerable<(string Key, object? Value)> Enumerate(object args)
    {
        switch (args)
        {
            case IEnumerable<KeyValuePair<string, object?>> pairs:
                foreach (KeyValuePair<string, object?> pair in pairs)
                {
                    yield return (pair.Key, pair.Value);
                }

                break;

            case IDictionary dictionary:
                foreach (DictionaryEntry entry in dictionary)
                {
                    yield return (Convert.ToString(entry.Key) ?? string.Empty, entry.Value);
                }

                break;

            default:
                foreach (PropertyInfo property in args.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (property.GetIndexParameters().Length == 0)
                    {
                        yield return (property.Name, property.GetValue(args));
                    }
                }

                break;
        }
    }
}
