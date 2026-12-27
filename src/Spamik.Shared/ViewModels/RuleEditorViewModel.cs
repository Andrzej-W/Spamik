using System.Collections.ObjectModel;
using System.ComponentModel;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Rules;
using Spamik.Core.Storage;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>
/// Editor of a single rule, displayed under the message table and under the rule table. In the message table
/// it also creates new rules for the selected message.
/// </summary>
[GenerateViewModel]
internal sealed partial class RuleEditorViewModel(
    RuleStore rules, SettingsStore settings, IDialogs dialogs, Func<IReadOnlyList<StoredMessage>> getMessages)
{
    /// <summary>Fields offered for the next condition, starting with those that identify a sender best.</summary>
    private static readonly MailField[] SuggestedFields =
    [
        MailField.SenderAddress, MailField.Subject, MailField.SenderName, MailField.SpfDomain, MailField.DkimDomain,
        MailField.RecipientAddress, MailField.RecipientName,
    ];

    /// <summary>Rules that classify the selected message as spam.</summary>
    private IReadOnlyList<int> matches = [];

    /// <summary>State without unsaved changes.</summary>
    private SpamRule saved = new();

    private bool isLoading;

    [GenerateProperty]
    private MatchMode mode;

    [GenerateProperty]
    private bool isEnabled = true;

    /// <summary>Number of the displayed rule, or <see langword="null"/> for a new one.</summary>
    [GenerateProperty]
    private int? number;

    /// <summary>Whether there is anything to edit.</summary>
    [GenerateProperty]
    private bool isOpen;

    public static IReadOnlyList<Option<MatchMode>> Modes { get; } = Labels.Modes;

    /// <summary>Selected message, or <see langword="null"/> when the editor is used in the rule table.</summary>
    public MailHeader? Message { get; private set; }

    public ObservableCollection<ConditionViewModel> Conditions { get; } = [];

    public bool HasChanges { get; private set; }

    public string Title => (Number, matches.Count) switch
    {
        (null, _) => Strings.NewRule,
        ({ } shown, > 1) when Position >= 0 =>
            Labels.Format(Strings.RuleTitleWithPosition, shown, Position + 1, matches.Count),
        ({ } shown, _) => Labels.Format(Strings.RuleTitle, shown),
    };

    public bool HasManyMatches => matches.Count > 1;

    /// <summary>A message with rules can still get another one.</summary>
    public bool CanAddRule => Message is not null && Number is not null;

    public string SaveText => Number is null ? Strings.AddRule : Strings.SaveChanges;

    public string PreviewText { get; private set; } = "";

    /// <summary>Notes about the rule, for example that it may also match wanted messages.</summary>
    public string Notes { get; private set; } = "";

    private int Position => Number is { } shown ? matches.ToList().IndexOf(shown) : -1;

    /// <summary>Displays the rules of a message, or a proposal of a new rule when there are none.</summary>
    /// <param name="message">Selected message.</param>
    /// <param name="ruleNumbers">Rules that classify the message as spam.</param>
    public void ShowMessage(MailHeader? message, IReadOnlyList<int> ruleNumbers)
    {
        var isSameMessage = message is not null && message.Key == Message?.Key;
        Message = message;
        matches = ruleNumbers;
        IsOpen = message is not null;
        if (isSameMessage && Number is { } shown && rules.Find(shown) is not null)
        {
            Load(shown);
        }
        else
        {
            Load(ruleNumbers.Count > 0 ? ruleNumbers[0] : null);
        }
    }

    /// <summary>Displays a rule without any message.</summary>
    public void ShowRule(int? ruleNumber)
    {
        Message = null;
        matches = [];
        IsOpen = ruleNumber is not null;
        Load(ruleNumber);
    }

    /// <summary>Asks about unsaved changes. Returns <see langword="true"/> when they can be dropped.</summary>
    public async Task<bool> ConfirmDiscardAsync()
    {
        if (!HasChanges)
        {
            return true;
        }

        if (!await dialogs.ConfirmAsync(Message is null ? Strings.ConfirmDiscardRule : Strings.ConfirmDiscardRuleForMessage))
        {
            return false;
        }

        Discard();
        return true;
    }

    /// <summary>Called after every change made by the user.</summary>
    public void OnDraftChanged()
    {
        if (isLoading)
        {
            return;
        }

        var draft = GetDraft();
        HasChanges = draft.IsEnabled != saved.IsEnabled || !draft.HasSameDefinition(saved);
        var isComplete = IsComplete(draft);
        PreviewText = isComplete
            ? Labels.Format(Strings.MatchingMessages, FindMatchingMessages(draft).Count)
            : Strings.RuleIncomplete;
        Notes = string.Join(Environment.NewLine, GetNotes(draft));
        RaiseAll();
    }

    private static bool IsComplete(SpamRule rule) =>
        rule.Conditions.Count > 0 && rule.Conditions.All(condition => condition.IsComplete);

    private void OnModeChanged() => OnDraftChanged();

    private void OnIsEnabledChanged() => OnDraftChanged();

    private void Load(int? ruleNumber)
    {
        isLoading = true;
        var rule = ruleNumber is { } existing ? rules.Find(existing) : null;
        Number = rule?.Number;
        saved = rule ?? new SpamRule { Conditions = IsOpen ? [SuggestCondition([])] : [] };
        Mode = saved.Mode;
        IsEnabled = saved.IsEnabled;
        Conditions.Clear();
        foreach (var condition in saved.Conditions)
        {
            Conditions.Add(new ConditionViewModel(this, condition));
        }

        isLoading = false;
        OnDraftChanged();
    }

    private SpamRule GetDraft() => new()
    {
        Number = Number ?? 0,
        IsEnabled = IsEnabled,
        Mode = Mode,
        Conditions = [.. Conditions.Select(condition => condition.ToCondition())],
    };

    /// <summary>Proposes the first unused field that has a value in the selected message.</summary>
    private RuleCondition SuggestCondition(IEnumerable<MailField> usedFields)
    {
        var free = SuggestedFields.Except(usedFields).ToList();
        var field = free.Find(candidate => !string.IsNullOrWhiteSpace(Message?.GetField(candidate)));
        if (string.IsNullOrWhiteSpace(Message?.GetField(field)))
        {
            field = free.Count > 0 ? free[0] : MailField.Subject;
        }

        return new RuleCondition(field, MatchOperator.Exact, Message?.GetField(field) ?? "");
    }

    private List<StoredMessage> FindMatchingMessages(SpamRule rule) =>
        [.. getMessages().Where(message => RuleMatcher.IsMatch(rule, message.Header))];

    private IEnumerable<string> GetNotes(SpamRule draft)
    {
        if (Message is not null && RuleMatcher.IsTrusted(rules.Current, Message))
        {
            yield return Strings.NoteTrustedSender;
        }

        if (Message is not null && IsComplete(draft) && !RuleMatcher.IsMatch(draft, Message))
        {
            yield return Strings.NoteNoMatch;
        }

        foreach (var risk in RuleRiskAnalyzer.Analyze(draft))
        {
            yield return Labels.Get(risk);
        }
    }

    [GenerateCommand]
    private void AddCondition()
    {
        Conditions.Add(new ConditionViewModel(this, SuggestCondition(Conditions.Select(condition => condition.ComparedField))));
        OnDraftChanged();
    }

    [GenerateCommand]
    private void RemoveCondition(ConditionViewModel condition)
    {
        Conditions.Remove(condition);
        OnDraftChanged();
    }

    private bool CanRemoveCondition(ConditionViewModel condition) => Conditions.Count > 1;

    [GenerateCommand]
    private void Save()
    {
        var draft = GetDraft();

        // The store reports the change before this method ends, and the draft must not look unsaved at that moment.
        var previous = saved;
        saved = draft;
        HasChanges = false;
        try
        {
            if (Number is { } existing && rules.Find(existing) is not null)
            {
                rules.Save(draft);
                Load(existing);
            }
            else
            {
                Load(rules.Add(draft));
            }
        }
        catch
        {
            saved = previous;
            OnDraftChanged();
            throw;
        }
    }

    private bool CanSave() => IsOpen && (HasChanges || Number is null) && IsComplete(GetDraft());

    [GenerateCommand]
    private void Discard() => Load(Number);

    private bool CanDiscard() => HasChanges;

    [GenerateCommand]
    private async void Delete()
    {
        if (Number is { } existing && await dialogs.ConfirmAsync(Labels.Format(Strings.ConfirmDeleteRule, existing)))
        {
            HasChanges = false;
            rules.Delete([existing]);
            if (Number == existing)
            {
                Load(matches.Where(match => match != existing).Select(match => (int?)match).FirstOrDefault());
            }
        }
    }

    private bool CanDelete() => Number is not null;

    /// <summary>Starts another rule for a message that already has some.</summary>
    [GenerateCommand]
    private async void AddRule()
    {
        if (await ConfirmDiscardAsync())
        {
            Load(null);
        }
    }

    [GenerateCommand]
    private void ShowPrevious() => Move(-1);

    private bool CanShowPrevious() => matches.Count > 0 && (Number is null || Position > 0);

    [GenerateCommand]
    private void ShowNext() => Move(1);

    private bool CanShowNext() => Number is not null && Position < matches.Count - 1;

    [GenerateCommand]
    private async void ShowMatches() =>
        await dialogs.ShowAsync(new MatchesViewModel(
            settings, FindMatchingMessages(GetDraft()).Select(message => new MatchRow(message))));

    private bool CanShowMatches() => IsComplete(GetDraft());

    private async void Move(int step)
    {
        // A new rule is placed after the last existing one.
        var target = (Number is null ? matches.Count : Position) + step;
        if (await ConfirmDiscardAsync() && matches.Count > 0)
        {
            Load(matches[Math.Clamp(target, 0, matches.Count - 1)]);
        }
    }

    /// <summary>Refreshes all calculated properties, because most of them depend on the whole rule.</summary>
    private void RaiseAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
