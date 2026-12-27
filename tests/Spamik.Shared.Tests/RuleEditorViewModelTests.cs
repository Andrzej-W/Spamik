using Spamik.Core.Model;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

internal sealed class RuleEditorViewModelTests : IAsyncDisposable
{
    private readonly TestApplication application = new();
    private readonly RuleEditorViewModel editor;

    public RuleEditorViewModelTests() => editor = new RuleEditorViewModel(
        application.Services.Rules,
        application.Services.Settings,
        application.Dialogs,
        () => [new StoredMessage("Test", TestApplication.CreateMessage(1))]);

    public ValueTask DisposeAsync() => application.DisposeAsync();

    [Test]
    public void Message_without_rules_gets_a_proposal_that_is_not_an_unsaved_change()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);

        Assert.That(
            editor.Conditions.Select(condition => condition.ToCondition()),
            Is.EqualTo([new RuleCondition(MailField.SenderAddress, MatchOperator.Exact, "promo@spam.example")]));
        Assert.That(editor.Mode, Is.EqualTo(MatchMode.All));
        Assert.That(editor.Number, Is.Null);
        Assert.That(editor.HasChanges, Is.False);
        Assert.That(editor.SaveCommand.CanExecute(null), Is.True);
    }

    [Test]
    public void Proposed_column_has_a_value_in_the_message()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1, sender: "", subject: " "), []);
        Assert.That(editor.Conditions[0].ComparedField, Is.EqualTo(MailField.SenderName));

        editor.AddConditionCommand.Execute(null);
        Assert.That(editor.Conditions[1].ComparedField, Is.EqualTo(MailField.SpfDomain));
    }

    [Test]
    public void Changing_the_column_takes_the_text_from_the_message()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);
        editor.Conditions[0].MatchOperator = MatchOperator.Contains;

        editor.Conditions[0].ComparedField = MailField.Subject;

        Assert.That(editor.Conditions[0].ToCondition(), Is.EqualTo(new RuleCondition(MailField.Subject, MatchOperator.Contains, "Offer")));
        Assert.That(editor.HasChanges, Is.True);
    }

    [Test]
    public void Changing_the_column_without_a_message_keeps_the_text()
    {
        editor.ShowRule(application.AddRule(MailField.Subject, MatchOperator.Exact, "offer"));

        editor.Conditions[0].ComparedField = MailField.SenderName;

        Assert.That(editor.Conditions[0].Value, Is.EqualTo("offer"));
    }

    [TestCase("", false)]
    [TestCase("   ", false)]
    [TestCase(null, false)]
    [TestCase(" offer ", true)]
    public void Only_a_text_with_visible_characters_can_be_saved(string? text, bool expected)
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);

        editor.Conditions[0].Value = text;

        Assert.That(editor.SaveCommand.CanExecute(null), Is.EqualTo(expected));
    }

    [Test]
    public void Saving_a_new_rule_keeps_spaces_and_displays_its_number()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);
        editor.Conditions[0].Value = " offer ";

        editor.SaveCommand.Execute(null);

        Assert.That(editor.Number, Is.EqualTo(1));
        Assert.That(editor.HasChanges, Is.False);
        Assert.That(application.Services.Rules.Find(1)!.Conditions[0].Value, Is.EqualTo(" offer "));
    }

    [Test]
    public void Saving_a_displayed_rule_changes_it_instead_of_adding_another()
    {
        var number = application.AddRule(MailField.Subject, MatchOperator.Exact, "offer");
        editor.ShowMessage(TestApplication.CreateMessage(1), [number]);

        editor.IsEnabled = false;
        editor.Mode = MatchMode.Any;
        editor.SaveCommand.Execute(null);

        Assert.That(application.Services.Rules.Current.Rules, Has.Count.EqualTo(1));
        var rule = application.Services.Rules.Current.Rules[0];
        Assert.That(rule.IsEnabled, Is.False);
        Assert.That(rule.Mode, Is.EqualTo(MatchMode.Any));
        Assert.That(editor.HasChanges, Is.False);
    }

    [Test]
    public async Task A_change_reverted_by_hand_is_not_an_unsaved_change()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);

        editor.Conditions[0].Value = "x";
        Assert.That(editor.HasChanges, Is.True);

        editor.Conditions[0].Value = "promo@spam.example";
        Assert.That(editor.HasChanges, Is.False);
        Assert.That(await editor.ConfirmDiscardAsync(), Is.True);
        Assert.That(application.Dialogs.QuestionCount, Is.EqualTo(0));
    }

    [TestCase(false, "x")]
    [TestCase(true, "promo@spam.example")]
    public async Task Unsaved_rule_is_dropped_only_after_a_confirmation(bool answer, string expectedText)
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);
        editor.Conditions[0].Value = "x";
        application.Dialogs.Answer = answer;

        Assert.That(await editor.ConfirmDiscardAsync(), Is.EqualTo(answer));

        Assert.That(application.Dialogs.QuestionCount, Is.EqualTo(1));
        Assert.That(editor.Conditions[0].Value, Is.EqualTo(expectedText));
        Assert.That(editor.HasChanges, Is.EqualTo(!answer));
    }

    [Test]
    public void All_rules_of_a_message_can_be_displayed_one_by_one()
    {
        var first = application.AddRule(MailField.Subject, MatchOperator.Exact, "offer");
        var second = application.AddRule(MailField.SenderName, MatchOperator.Exact, "shop");
        editor.ShowMessage(TestApplication.CreateMessage(1), [first, second]);
        Assert.That(editor.Number, Is.EqualTo(first));
        Assert.That(editor.ShowPreviousCommand.CanExecute(null), Is.False);

        editor.ShowNextCommand.Execute(null);
        Assert.That(editor.Number, Is.EqualTo(second));
        Assert.That(editor.ShowNextCommand.CanExecute(null), Is.False);

        editor.AddRuleCommand.Execute(null);
        Assert.That(editor.Number, Is.Null);

        editor.ShowPreviousCommand.Execute(null);
        Assert.That(editor.Number, Is.EqualTo(second));
    }

    [Test]
    public void Deleting_a_rule_displays_the_next_one_of_the_message()
    {
        var first = application.AddRule(MailField.Subject, MatchOperator.Exact, "offer");
        var second = application.AddRule(MailField.SenderName, MatchOperator.Exact, "shop");
        editor.ShowMessage(TestApplication.CreateMessage(1), [first, second]);

        editor.DeleteCommand.Execute(null);
        Assert.That(application.Services.Rules.Current.Rules, Has.Count.EqualTo(2));

        application.Dialogs.Answer = true;
        editor.DeleteCommand.Execute(null);

        Assert.That(application.Services.Rules.Current.Rules.Select(rule => rule.Number), Is.EqualTo([second]));
        Assert.That(editor.Number, Is.EqualTo(second));
    }

    [Test]
    public void The_last_condition_cannot_be_removed()
    {
        editor.ShowMessage(TestApplication.CreateMessage(1), []);
        Assert.That(editor.RemoveConditionCommand.CanExecute(editor.Conditions[0]), Is.False);

        editor.AddConditionCommand.Execute(null);
        editor.RemoveConditionCommand.Execute(editor.Conditions[0]);

        Assert.That(editor.Conditions.Select(condition => condition.ComparedField), Is.EqualTo([MailField.Subject]));
    }

    [Test]
    public void Notes_explain_why_the_rule_does_not_match_the_message()
    {
        application.Services.Rules.AddTrustedSender("spam.example");
        editor.ShowMessage(TestApplication.CreateMessage(1), []);
        Assert.That(editor.Notes, Is.EqualTo(Strings.NoteTrustedSender));

        editor.Conditions[0].Value = "somebody@else.example";
        Assert.That(editor.Notes, Contains.Substring(Strings.NoteNoMatch).Using(StringComparison.Ordinal));
    }
}
