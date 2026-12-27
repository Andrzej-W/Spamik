namespace Spamik.Core.Rules;

/// <summary>
/// An entry of the trusted list: a full address ("anna@example.com") or a domain ("example.com"), which also
/// covers its subdomains.
/// </summary>
internal static class TrustedSender
{
    /// <summary>Returns the entry in the stored form, or <see langword="null"/> when it is not valid.</summary>
    public static string? Parse(string? text)
    {
        var entry = text?.Trim().TrimStart('@');
        if (string.IsNullOrEmpty(entry) || entry.Any(char.IsWhiteSpace))
        {
            return null;
        }

        var parts = entry.Split('@');
        var domain = parts[^1];
        var isValid = parts.Length <= 2
            && parts[0].Length > 0
            && domain.Contains('.', StringComparison.Ordinal)
            && !domain.StartsWith('.', StringComparison.Ordinal)
            && !domain.EndsWith('.', StringComparison.Ordinal);
        return isValid ? entry : null;
    }

    public static bool IsMatch(string entry, string address)
    {
        if (entry.Contains('@', StringComparison.Ordinal))
        {
            return address.Equals(entry, StringComparison.OrdinalIgnoreCase);
        }

        var domain = address[(address.LastIndexOf('@', StringComparison.Ordinal) + 1)..];
        return domain.Equals(entry, StringComparison.OrdinalIgnoreCase)
            || domain.EndsWith($".{entry}", StringComparison.OrdinalIgnoreCase);
    }
}
