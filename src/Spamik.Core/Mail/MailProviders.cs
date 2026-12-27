using Spamik.Core.Model;

namespace Spamik.Core.Mail;

/// <summary>Connection data of mail services with a dedicated entry in the account editor.</summary>
internal static class MailProviders
{
    /// <summary>Page where the user can create an app password, or <see langword="null"/> when it is not needed.</summary>
    public static Uri? GetAppPasswordPage(MailProvider provider) => provider switch
    {
        MailProvider.Gmail => new Uri("https://myaccount.google.com/apppasswords"),
        MailProvider.ICloud => new Uri("https://account.apple.com/account/manage"),
        _ => null,
    };

    /// <summary>Fills in the connection data that the user does not enter for a known service.</summary>
    public static MailAccount ApplyDefaults(MailAccount account) => account.Provider switch
    {
        MailProvider.Gmail => account with { Host = "imap.gmail.com", Port = 993, Security = ConnectionSecurity.Tls },
        MailProvider.ICloud => account with { Host = "imap.mail.me.com", Port = 993, Security = ConnectionSecurity.Tls },
        _ => account,
    };

    /// <summary>App passwords are displayed in groups separated with spaces, which are not a part of the password.</summary>
    public static string CleanPassword(MailProvider provider, string password) =>
        GetAppPasswordPage(provider) is null
            ? password
            : string.Concat(password.Where(character => !char.IsWhiteSpace(character)));
}
