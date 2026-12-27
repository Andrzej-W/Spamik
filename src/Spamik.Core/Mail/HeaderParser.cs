using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MimeKit;
using Spamik.Core.Model;
using Spamik.Core.Rules;

namespace Spamik.Core.Mail;

/// <summary>Converts raw message headers to texts that can be displayed and compared.</summary>
internal static partial class HeaderParser
{
    /// <summary>Headers that have to be downloaded from the server.</summary>
    public static IReadOnlyList<HeaderId> RequiredHeaders { get; } =
    [
        HeaderId.From, HeaderId.To, HeaderId.Subject, HeaderId.MessageId,
        HeaderId.AuthenticationResults, HeaderId.DkimSignature,
    ];

    private static readonly Encoding FallbackEncoding = GetFallbackEncoding();

    private static readonly ParserOptions Options = new()
    {
        CharsetEncoding = FallbackEncoding,
        AllowUnquotedCommasInAddresses = true,
    };

    public static MailHeader Parse(
        Guid accountId, MailFolderKind folder, uint uid, DateTimeOffset receivedAt, HeaderList headers)
    {
        var (senderName, senderAddress) = ParseAddresses(headers, HeaderId.From);
        var (recipientName, recipientAddress) = ParseAddresses(headers, HeaderId.To);
        var messageId = GetText(headers, HeaderId.MessageId).Trim();
        var results = headers
            .Where(header => header.Id == HeaderId.AuthenticationResults)
            .SelectMany(header => ParseAuthenticationResults(header.GetValue(FallbackEncoding)))
            .ToList();
        var (spfDomain, spfOutcome) = FindSpf(results);
        var dkimDomain = FindDkimDomain(GetText(headers, HeaderId.DkimSignature));

        return new MailHeader
        {
            Folder = folder,
            Uid = uid,
            Key = CreateKey(accountId, messageId, headers, receivedAt),
            MessageId = messageId,
            SenderName = senderName,
            SenderAddress = senderAddress,
            RecipientName = recipientName,
            RecipientAddress = recipientAddress,
            Subject = TextNormalizer.ToDisplayText(GetText(headers, HeaderId.Subject)),
            ReceivedAt = receivedAt,
            SpfDomain = spfDomain,
            SpfOutcome = spfOutcome,
            DkimDomain = dkimDomain,
            DkimOutcome = FindDkimOutcome(results, dkimDomain),
        };
    }

    /// <summary>
    /// Raw 8-bit texts without a declared character set are not valid, but spam contains them. When such a text is not
    /// valid UTF-8, the most probable character set is the one used by Windows in the user's country.
    /// </summary>
    private static Encoding GetFallbackEncoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var codePage = CultureInfo.CurrentCulture.TextInfo.ANSICodePage;
        return codePage is 0 or 65001 ? Encoding.Latin1 : Encoding.GetEncoding(codePage);
    }

    private static string GetText(HeaderList headers, HeaderId id) =>
        headers.FirstOrDefault(header => header.Id == id)?.GetValue(FallbackEncoding) ?? "";

    private static (string Name, string Address) ParseAddresses(HeaderList headers, HeaderId id)
    {
        if (headers.FirstOrDefault(header => header.Id == id) is not { } header)
        {
            return ("", "");
        }

        if (InternetAddressList.TryParse(Options, header.RawValue, out var list) && list.Mailboxes.Any())
        {
            var mailboxes = list.Mailboxes.ToList();
            return (Join(mailboxes.Select(mailbox => mailbox.Name)), Join(mailboxes.Select(mailbox => mailbox.Address)));
        }

        // Spam often contains addresses that break the rules. Show as much as can be read.
        var text = header.GetValue(FallbackEncoding);
        var match = AddressPattern().Match(text);
        return match.Success
            ? (Join([text.Replace(match.Value, "", StringComparison.Ordinal).Trim(' ', '<', '>', '"')]), Join([match.Value]))
            : (Join([text]), "");
    }

    private static string Join(IEnumerable<string?> values) =>
        string.Join(
            MailAddressSeparator.Text,
            values.Select(value => TextNormalizer.ToDisplayText(value ?? "")).Where(value => value.Length > 0));

    /// <summary>
    /// The identifier does not include the folder, so a message moved to another folder is not counted again:
    /// servers should keep the time of receiving when they move a message (RFC 3501, RFC 6851). Different messages with
    /// the same Message-ID get different identifiers.
    /// </summary>
    private static string CreateKey(Guid accountId, string messageId, HeaderList headers, DateTimeOffset receivedAt)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Append(accountId.ToByteArray());
        Append(Encoding.UTF8.GetBytes(messageId));
        foreach (var id in new[] { HeaderId.From, HeaderId.Subject })
        {
            Append(headers.FirstOrDefault(header => header.Id == id)?.RawValue ?? []);
        }

        Append(BitConverter.GetBytes(receivedAt.ToUnixTimeSeconds()));
        return Convert.ToBase64String(hash.GetHashAndReset().AsSpan(0, 16));

        // The length separates the values, so that "ab" + "c" differs from "a" + "bc".
        void Append(byte[] data)
        {
            hash.AppendData(BitConverter.GetBytes(data.Length));
            hash.AppendData(data);
        }
    }

    /// <summary>Splits a header into results of single methods, for example "spf=pass smtp.mailfrom=example.com".</summary>
    private static string[] ParseAuthenticationResults(string header)
    {
        // Comments in parentheses can be nested and can contain any text, also one that looks like a result.
        string previous;
        do
        {
            previous = header;
            header = CommentPattern().Replace(header, " ");
        }
        while (header != previous);

        return header.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static (string Domain, AuthenticationOutcome Outcome) FindSpf(List<string> results)
    {
        foreach (var result in results)
        {
            var match = MailFromPattern().Match(result);
            if (match.Success)
            {
                return (GetDomain(match.Groups["value"].Value), GetOutcome(result, "spf"));
            }
        }

        // The server may report the result without the domain.
        return ("", results.Select(result => GetOutcome(result, "spf")).FirstOrDefault(IsKnown));
    }

    private static string FindDkimDomain(string signature)
    {
        foreach (var tag in signature.Split(';'))
        {
            var separator = tag.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0 && tag.AsSpan(0, separator).Trim().Equals("d", StringComparison.OrdinalIgnoreCase))
            {
                // Long headers are folded, which can leave spaces inside the value.
                return GetDomain(string.Concat(tag[(separator + 1)..].Where(character => !char.IsWhiteSpace(character))));
            }
        }

        return "";
    }

    private static AuthenticationOutcome FindDkimOutcome(List<string> results, string domain)
    {
        if (domain.Length == 0)
        {
            return AuthenticationOutcome.Unknown;
        }

        // A message can have many signatures. Prefer the result that belongs to the displayed domain.
        var signatures = results.Where(result => IsKnown(GetOutcome(result, "dkim"))).ToList();
        var own = signatures.Find(result => DkimIdentityPattern().Matches(result)
            .Any(match => GetDomain(match.Groups["value"].Value) == domain));
        return own is not null ? GetOutcome(own, "dkim")
            : signatures.Count == 1 && !DkimIdentityPattern().IsMatch(signatures[0]) ? GetOutcome(signatures[0], "dkim")
            : AuthenticationOutcome.Unknown;
    }

    private static bool IsKnown(AuthenticationOutcome outcome) => outcome != AuthenticationOutcome.Unknown;

    private static AuthenticationOutcome GetOutcome(string result, string method)
    {
        var match = OutcomePattern().Match(result);
        if (!match.Success || !match.Groups["method"].Value.Equals(method, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticationOutcome.Unknown;
        }

        return match.Groups["outcome"].Value.ToUpperInvariant() switch
        {
            "PASS" => AuthenticationOutcome.Pass,
            "FAIL" or "HARDFAIL" or "POLICY" => AuthenticationOutcome.Fail,
            "SOFTFAIL" => AuthenticationOutcome.SoftFail,
            "NEUTRAL" => AuthenticationOutcome.Neutral,
            "NONE" => AuthenticationOutcome.None,
            "TEMPERROR" or "PERMERROR" or "ERROR" => AuthenticationOutcome.Error,
            _ => AuthenticationOutcome.Unknown,
        };
    }

    /// <summary>Returns the domain of an address. The value can also be a domain without the user name.</summary>
    [SuppressMessage("Globalization", "CA1308", Justification = "Domains are written in lower case.")]
    private static string GetDomain(string value) =>
        TextNormalizer.ToDisplayText(value[(value.LastIndexOf('@', StringComparison.Ordinal) + 1)..]).Trim('.', '<', '>', '"').ToLowerInvariant();

    [GeneratedRegex("""[^\s<>"(),;:]+@[^\s<>"(),;:]+""", RegexOptions.CultureInvariant)]
    private static partial Regex AddressPattern();

    [GeneratedRegex(@"\([^()]*\)", RegexOptions.CultureInvariant)]
    private static partial Regex CommentPattern();

    [GeneratedRegex("""\bsmtp\.mailfrom\s*=\s*"?(?<value>[^\s;"]+)""", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex MailFromPattern();

    [GeneratedRegex("""\bheader\.[di]\s*=\s*"?(?<value>[^\s;"]+)""", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex DkimIdentityPattern();

    // The server name can stand before the first result when the separator is missing.
    [GeneratedRegex(@"(?:^|\s)(?<method>[a-z][a-z0-9-]*)(?:/\d+)?\s*=\s*(?<outcome>[a-z]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex OutcomePattern();
}
