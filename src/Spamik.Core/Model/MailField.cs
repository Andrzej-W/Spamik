namespace Spamik.Core.Model;

/// <summary>
/// Message properties that a rule condition can check. The member names are stored in the rules file,
/// so they do not depend on the display language and must not be renamed.
/// </summary>
internal enum MailField
{
    RecipientName,
    RecipientAddress,
    SenderName,
    SenderAddress,
    Subject,
    SpfDomain,
    DkimDomain,
}
