using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using Spamik.Core.Model;

namespace Spamik.Core.Mail;

internal sealed class ImapConnector : IMailboxConnector
{
    private const int TimeoutMilliseconds = 30_000;

    public async Task<IMailboxSession> ConnectAsync(
        MailAccount account, string password, CancellationToken cancellationToken)
    {
        if (account.Security == ConnectionSecurity.None && !IsLocalHost(account.Host))
        {
            throw new MailException(MailError.EncryptionRequired, null);
        }

#pragma warning disable CA2000 // The returned session owns the client.
        var client = new ImapClient();
#pragma warning restore CA2000
        try
        {
            client.Timeout = TimeoutMilliseconds;
            client.ServerCertificateValidationCallback = ValidateCertificate;
            var options = account.Security switch
            {
                ConnectionSecurity.Tls => SecureSocketOptions.SslOnConnect,
                ConnectionSecurity.StartTls => SecureSocketOptions.StartTls,
                _ => SecureSocketOptions.None,
            };
            await client.ConnectAsync(account.Host, account.Port, options, cancellationToken).ConfigureAwait(false);
            await client.AuthenticateAsync(account.UserName, password, cancellationToken).ConfigureAwait(false);
            return new ImapSession(client, account);
        }
        catch (Exception exception)
        {
            await client.DisposeAsync().ConfigureAwait(false);
            if (TryTranslate(exception, cancellationToken) is { } translated)
            {
                throw translated;
            }

            throw;
        }
    }

    /// <summary>Converts errors reported by the mail library, or returns <see langword="null"/> for other errors.</summary>
    public static MailException? TryTranslate(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        MailException => null,
        AuthenticationException => new MailException(MailError.Authentication, exception),

        // Without a certificate the server did not even start encryption, usually because of a wrong port or mode.
        SslHandshakeException handshake => new MailException(
            handshake.ServerCertificate is null ? MailError.Connection : MailError.Certificate, exception),
        OperationCanceledException when cancellationToken.IsCancellationRequested => null,
        OperationCanceledException or TimeoutException or SocketException or IOException or ProtocolException
            or ServiceNotConnectedException or NotSupportedException => new MailException(MailError.Connection, exception),
        CommandException or ServiceNotAuthenticatedException => new MailException(MailError.Unexpected, exception),
        _ => null,
    };

    private static bool IsLocalHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

    /// <summary>
    /// Accepts only trusted certificates. A revoked certificate is rejected, but an unavailable revocation list
    /// is not an error, which is also how web browsers work.
    /// </summary>
    private static bool ValidateCertificate(
        object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors) =>
        errors == SslPolicyErrors.None
        || (errors == SslPolicyErrors.RemoteCertificateChainErrors
            && chain is { ChainStatus.Length: > 0 }
            && chain.ChainStatus.All(status =>
                status.Status is X509ChainStatusFlags.RevocationStatusUnknown or X509ChainStatusFlags.OfflineRevocation));
}
