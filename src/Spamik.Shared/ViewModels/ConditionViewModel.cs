using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;

namespace Spamik.Shared.ViewModels;

/// <summary>One condition in the rule editor.</summary>
[GenerateViewModel]
internal sealed partial class ConditionViewModel
{
    private readonly RuleEditorViewModel editor;

    [GenerateProperty]
    private MailField comparedField;

    [GenerateProperty]
    private MatchOperator matchOperator;

    [GenerateProperty]
    private string? value;

    public ConditionViewModel(RuleEditorViewModel editor, RuleCondition condition)
    {
        this.editor = editor;
        comparedField = condition.Field;
        matchOperator = condition.Operator;
        value = condition.Value;
    }

    public static IReadOnlyList<Option<MailField>> Fields { get; } = Labels.Fields;

    public static IReadOnlyList<Option<MatchOperator>> Operators { get; } = Labels.Operators;

    public RuleCondition ToCondition() => new(ComparedField, MatchOperator, Value ?? "");

    /// <summary>Returns the text read by screen readers.</summary>
    public override string ToString() => Labels.Describe(ToCondition());

    private void OnComparedFieldChanged()
    {
        // The text comes from the selected message. Without one the user edits a rule from the list, so it stays.
        if (editor.Message is { } message)
        {
            Value = message.GetField(ComparedField);
        }

        OnConditionChanged();
    }

    private void OnMatchOperatorChanged() => OnConditionChanged();

    private void OnValueChanged() => OnConditionChanged();

    private void OnConditionChanged()
    {
        editor.OnDraftChanged();
    }
}
