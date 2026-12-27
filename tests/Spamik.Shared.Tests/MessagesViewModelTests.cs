using Spamik.Core.Model;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

internal sealed class MessagesViewModelTests : IAsyncDisposable
{
    private static readonly MailAccount Account = new() { Name = "Home", UserName = "anna@example.com" };

    private readonly TestApplication application = new();
    private readonly MessagesViewModel messages;

    public MessagesViewModelTests()
    {
        application.Services.Vault.Create("correct horse");
        application.Services.Settings.Update(settings => settings with { Accounts = [Account] });
        Store(1, 2, 3);
        messages = new MessagesViewModel(application.Services, application.Dialogs);
    }

    [SetUp]
    public Task OpenSpam() => messages.OpenAsync(new FolderPage(Account.Id, MailFolderKind.Spam));

    public ValueTask DisposeAsync() => application.DisposeAsync();

    [Test]
    public void Rule_numbers_are_updated_after_every_change_of_rules()
    {
        application.AddRule(MailField.Subject, MatchOperator.StartsWith, "offer");
        application.AddRule(MailField.Subject, MatchOperator.Exact, "offer 2");

        Assert.That(messages.Rows.Select(row => row.RuleNumbers), Is.EqualTo(["1", "1, 2", "1"]));

        application.Services.Rules.Delete([1]);
        Assert.That(messages.Rows.Select(row => row.RuleNumbers), Is.EqualTo(["", "2", ""]));
    }

    [Test]
    public void Message_with_an_unfinished_rule_stays_in_the_table()
    {
        messages.CurrentRow = messages.Rows[1];
        messages.Editor.Conditions[0].Value = "@spam.example";

        Store(3, 4);
        application.Services.Rules.AddTrustedSender("example.org");

        Assert.That(messages.Rows.Select(row => row.Header.Uid), Is.EqualTo([2u, 3u, 4u]));
        Assert.That(messages.Editor.Conditions[0].Value, Is.EqualTo("@spam.example"));
    }

    [Test]
    public void Message_deleted_from_the_server_disappears_from_the_table()
    {
        messages.CurrentRow = messages.Rows[1];

        Store(3, 4);
        application.Services.Rules.AddTrustedSender("example.org");

        Assert.That(messages.Rows.Select(row => row.Header.Uid), Is.EqualTo([3u, 4u]));
    }

    [TestCase(false, MailFolderKind.Spam)]
    [TestCase(true, MailFolderKind.Inbox)]
    public async Task Another_folder_is_opened_only_when_the_unfinished_rule_can_be_dropped(bool answer, MailFolderKind expectedFolder)
    {
        messages.CurrentRow = messages.Rows[0];
        messages.Editor.Conditions[0].Value = "@spam.example";
        application.Dialogs.Answer = answer;

        Assert.That(await messages.OpenAsync(new FolderPage(Account.Id, MailFolderKind.Inbox)), Is.EqualTo(answer));

        Assert.That(messages.Page!.Folder, Is.EqualTo(expectedFolder));
        Assert.That(messages.Rows, Has.Count.EqualTo(answer ? 0 : 3));
    }

    private void Store(params uint[] identifiers)
    {
        var spam = new FolderCache
        {
            Messages = [.. identifiers.Select(uid => TestApplication.CreateMessage(uid, subject: $"Offer {uid}"))],
        };
        application.Services.Mail.Save(Account.Id, new MailCache { Spam = spam });
    }
}
