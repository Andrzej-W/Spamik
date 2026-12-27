using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;

namespace Spamik.Shared.ViewModels;

/// <summary>Message in the message table.</summary>
[GenerateViewModel]
internal sealed partial class MessageRow(MailHeader header)
{
    private IReadOnlyList<int> rules = [];

    public MailHeader Header { get; } = header;

    public string RecipientName => Header.RecipientName;

    public string RecipientAddress => Header.RecipientAddress;

    public string SenderName => Header.SenderName;

    public string SenderAddress => Header.SenderAddress;

    public string Subject => Header.Subject;

    public DateTime ReceivedAt => Header.ReceivedAt.LocalDateTime;

    public string SpfDomain => Header.SpfDomain;

    public string SpfOutcome => Labels.Get(Header.SpfOutcome);

    public string DkimDomain => Header.DkimDomain;

    public string DkimOutcome => Labels.Get(Header.DkimOutcome);

    /// <summary>Numbers of rules that classify the message as spam.</summary>
    public IReadOnlyList<int> Rules
    {
        get => rules;
        set
        {
            if (!rules.SequenceEqual(value))
            {
                rules = value;
                PropertyChanged?.Invoke(this, new(nameof(RuleNumbers)));
                PropertyChanged?.Invoke(this, new(nameof(FirstRule)));
            }
        }
    }

    public string RuleNumbers => Labels.Join(Rules);

    /// <summary>Used for sorting, because numbers displayed as text would be in the wrong order.</summary>
    public int? FirstRule => Rules.Count > 0 ? Rules[0] : null;
}
