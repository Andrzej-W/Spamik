namespace Spamik.Core.Mail;

public enum MailError
{
    /// <summary>The server cannot be reached or the connection was interrupted.</summary>
    Connection,

    /// <summary>The server uses a certificate that is not trusted.</summary>
    Certificate,

    /// <summary>The server rejected the user name or the password.</summary>
    Authentication,

    /// <summary>The stored password is missing or cannot be decrypted.</summary>
    PasswordMissing,

    /// <summary>An unencrypted connection to another computer was requested.</summary>
    EncryptionRequired,
    SpamFolderNotFound,
    TrashFolderNotFound,

    /// <summary>The server refused to delete messages.</summary>
    Deletion,
    Unexpected,
}

/// <summary>A problem with a mail server that can be explained to the user.</summary>
public sealed class MailException : Exception
{
    public MailException()
        : this(MailError.Unexpected, null)
    {
    }

    public MailException(string message)
        : base(message)
    {
        Error = MailError.Unexpected;
    }

    public MailException(string message, Exception innerException)
        : base(message, innerException)
    {
        Error = MailError.Unexpected;
    }

    public MailException(MailError error, Exception? innerException)
        : base(innerException?.Message ?? error.ToString(), innerException)
    {
        Error = error;
    }

    public MailError Error { get; }
}
