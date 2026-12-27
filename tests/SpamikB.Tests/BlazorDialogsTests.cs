using SpamikB.Services;

namespace SpamikB.Tests;

internal sealed class BlazorDialogsTests
{
    private readonly BlazorDialogs dialogs = new() { IsPageReady = true, IsWindowDisplayed = () => true };

    [TestCase(true)]
    [TestCase(false)]
    public async Task Question_waits_for_the_answer(bool answer)
    {
        var changes = 0;
        dialogs.Changed += (_, _) => changes++;

        var result = dialogs.ConfirmAsync("Delete?");

        Assert.That(result.IsCompleted, Is.False);
        Assert.That(dialogs.Open.Single().Content, Is.EqualTo(new Question("Delete?")));
        dialogs.Close(dialogs.Open[0], answer);
        Assert.That(await result, Is.EqualTo(answer));
        Assert.That(dialogs.Open, Is.Empty);
        Assert.That(changes, Is.EqualTo(2));
    }

    [Test]
    public async Task Newer_dialog_covers_the_older_one()
    {
        var older = dialogs.ConfirmAsync("First");
        var newer = dialogs.ShowErrorAsync("Second");

        Assert.That(
            dialogs.Open.Select(dialog => dialog.Content),
            Is.EqualTo(new object[] { new Question("First"), new ErrorMessage("Second") }));
        dialogs.Close(dialogs.Open[1], isAccepted: true);
        await newer;
        Assert.That(older.IsCompleted, Is.False);
    }

    [Test]
    public void Closing_a_dialog_twice_changes_nothing()
    {
        _ = dialogs.ConfirmAsync("Delete?");
        var dialog = dialogs.Open[0];
        dialogs.Close(dialog, isAccepted: false);
        dialogs.Changed += (_, _) => Assert.Fail("The dialog is already closed.");

        dialogs.Close(dialog, isAccepted: true);

        Assert.That(dialog.Result.Result, Is.False);
    }

    /// <summary>The code that asked must not wait forever, and the next error could not be displayed in the same way.</summary>
    [Test]
    public async Task Dialog_that_cannot_be_displayed_is_answered_with_no()
    {
        var messages = new List<string>();
        dialogs.ShowOutsidePage = messages.Add;
        var answer = dialogs.ConfirmAsync("Delete?");

        dialogs.Abandon(dialogs.Open[0]);
        await dialogs.ShowErrorAsync("Broken dialog");

        Assert.That(await answer, Is.False);
        Assert.That(dialogs.Open, Is.Empty);
        Assert.That(messages, Is.EqualTo(["Broken dialog"]));
    }

    /// <summary>The question about the password can appear while only the icon in the notification area is visible.</summary>
    [Test]
    public void Dialog_opens_the_hidden_window()
    {
        var openings = 0;
        dialogs.IsWindowDisplayed = () => false;
        dialogs.OpenWindow = () => openings++;

        _ = dialogs.ConfirmAsync("Delete?");

        Assert.That(openings, Is.EqualTo(1));
        Assert.That(dialogs.Open, Has.Count.EqualTo(1));
    }
}
