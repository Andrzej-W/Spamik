using System.Globalization;
using Spamik.Core.Mail;
using Spamik.Core.Model;
using Spamik.Core.Rules;
using Spamik.Shared.Resources;

namespace Spamik.Shared.ViewModels;

/// <summary>Item of a drop-down list.</summary>
internal sealed record Option<T>(T Value, string Text)
{
    /// <summary>Returns the text read by screen readers.</summary>
    public override string ToString() => Text;
}

/// <summary>Displayed names of values in the current interface language.</summary>
internal static class Labels
{
    public static IReadOnlyList<Option<MailField>> Fields => GetOptions<MailField>(Get);

    public static IReadOnlyList<Option<MatchOperator>> Operators => GetOptions<MatchOperator>(Get);

    public static IReadOnlyList<Option<MatchMode>> Modes => GetOptions<MatchMode>(Get);

    public static IReadOnlyList<Option<ConnectionSecurity>> SecurityModes => GetOptions<ConnectionSecurity>(Get);

    public static string Get(MailField field) => field switch
    {
        MailField.RecipientName => Strings.FieldRecipientName,
        MailField.RecipientAddress => Strings.FieldRecipientAddress,
        MailField.SenderName => Strings.FieldSenderName,
        MailField.SenderAddress => Strings.FieldSenderAddress,
        MailField.Subject => Strings.FieldSubject,
        MailField.SpfDomain => Strings.FieldSpfDomain,
        MailField.DkimDomain => Strings.FieldDkimDomain,
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
    };

    public static string Get(MatchOperator value) => value switch
    {
        MatchOperator.Exact => Strings.OperatorExact,
        MatchOperator.StartsWith => Strings.OperatorStartsWith,
        MatchOperator.EndsWith => Strings.OperatorEndsWith,
        MatchOperator.Contains => Strings.OperatorContains,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
    };

    public static string Get(MatchMode mode) => mode == MatchMode.All ? Strings.ModeAll : Strings.ModeAny;

    public static string Get(ConnectionSecurity security) => security switch
    {
        ConnectionSecurity.Tls => Strings.SecurityTls,
        ConnectionSecurity.StartTls => Strings.SecurityStartTls,
        ConnectionSecurity.None => Strings.SecurityNone,
        _ => throw new ArgumentOutOfRangeException(nameof(security), security, null),
    };

    public static string Get(MailFolderKind folder) =>
        folder == MailFolderKind.Spam ? Strings.FolderSpam : Strings.FolderInbox;

    public static string Get(DeletionMode mode) =>
        mode == DeletionMode.Trash ? Strings.DeletedToTrash : Strings.DeletedPermanently;

    public static string Get(AuthenticationOutcome outcome) => outcome switch
    {
        AuthenticationOutcome.Unknown => "",
        AuthenticationOutcome.Pass => Strings.OutcomePass,
        AuthenticationOutcome.Fail => Strings.OutcomeFail,
        AuthenticationOutcome.SoftFail => Strings.OutcomeSoftFail,
        AuthenticationOutcome.Neutral => Strings.OutcomeNeutral,
        AuthenticationOutcome.None => Strings.OutcomeNone,
        AuthenticationOutcome.Error => Strings.OutcomeError,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };

    public static string Get(MailError error) => error switch
    {
        MailError.Connection => Strings.ErrorConnection,
        MailError.Certificate => Strings.ErrorCertificate,
        MailError.Authentication => Strings.ErrorAuthentication,
        MailError.PasswordMissing => Strings.ErrorPasswordMissing,
        MailError.EncryptionRequired => Strings.ErrorEncryptionRequired,
        MailError.SpamFolderNotFound => Strings.ErrorSpamFolderNotFound,
        MailError.TrashFolderNotFound => Strings.ErrorTrashFolderNotFound,
        MailError.Deletion => Strings.ErrorDeletion,
        MailError.Unexpected => Strings.ErrorUnexpected,
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };

    public static string Get(RuleRisk risk) => risk == RuleRisk.SharedDomain ? Strings.RiskSharedDomain : Strings.RiskShortText;

    /// <summary>Describes the conditions of a rule in one line.</summary>
    public static string Describe(SpamRule rule) => string.Join(
        rule.Mode == MatchMode.All ? $" {Strings.And} " : $" {Strings.Or} ",
        rule.Conditions.Select(Describe));

    public static string Describe(RuleCondition condition) =>
        $"{Get(condition.Field)} {Get(condition.Operator)} \"{condition.Value}\"";

    public static string Join(IEnumerable<int> ruleNumbers) =>
        string.Join(", ", ruleNumbers.Select(number => number.ToString(CultureInfo.CurrentCulture)));

    /// <summary>Formats a text from the resources with values in the format chosen in Windows.</summary>
    public static string Format(string text, params object[] values) => string.Format(CultureInfo.CurrentCulture, text, values);

    private static IReadOnlyList<Option<T>> GetOptions<T>(Func<T, string> getText)
        where T : struct, Enum => [.. Enum.GetValues<T>().Select(value => new Option<T>(value, getText(value)))];
}
