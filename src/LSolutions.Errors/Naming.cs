namespace LSolutions.Errors;

/// <summary>
///     Naming helpers shared with LSolutions.Api.Errors.
/// </summary>
internal static class Naming
{
    /// <summary>
    ///     Camel-cases each dotted segment: <c>Address.Street</c> becomes <c>address.street</c>.
    /// </summary>
    public static string ToCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        return string.Join('.', name.Split('.').Select(segment =>
            string.IsNullOrEmpty(segment) || char.IsLower(segment[0])
                ? segment
                : char.ToLowerInvariant(segment[0]) + segment[1..]));
    }
}
