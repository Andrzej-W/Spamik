using Spamik.Core.Model;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

/// <summary>Checks the order of the items in the navigation pane and the numbers next to folders.</summary>
internal sealed class NavigationTests : IAsyncDisposable
{
    private static readonly MailAccount Home = new() { Name = "Home", UserName = "anna@example.com" };
    private static readonly MailAccount Work = new() { Name = "Work", UserName = "anna@example.org" };

    private static readonly Type[] BottomPages =
    [
        typeof(RulesViewModel), typeof(TrustedSendersViewModel), typeof(HistoryViewModel), typeof(AccountsViewModel), typeof(SettingsViewModel),
    ];

    private readonly TestApplication application = new();
    private MainViewModel main = null!;

    [SetUp]
    public void CreateMain()
    {
        SetAccounts(Home, Work);
        main = new MainViewModel(application.Services, application.Dialogs, restart: () => { });
    }

    public ValueTask DisposeAsync() => application.DisposeAsync();

    [Test]
    public void Mail_servers_are_above_all_other_items()
    {
        Assert.That(GetTitles(isAtBottom: false), Is.EqualTo(["Home", "Work"]));
        Assert.That(GetBottomPages(), Is.EqualTo(BottomPages));
        Assert.That(main.Items.Select(item => item.IsAtBottom), Is.Ordered);
    }

    [Test]
    public void Folders_are_in_the_same_part_of_the_pane_as_their_server()
    {
        var folders = main.Items.SelectMany(item => item.Children).ToList();

        Assert.That(folders, Has.Count.EqualTo(4));
        Assert.That(folders.Select(item => item.IsAtBottom), Has.All.False);
    }

    [Test]
    public void Change_of_mail_servers_leaves_the_other_items_at_the_bottom()
    {
        SetAccounts(Work);
        Assert.That(GetTitles(isAtBottom: false), Is.EqualTo(["Work"]));

        SetAccounts();
        Assert.That(GetTitles(isAtBottom: false), Is.Empty);
        Assert.That(GetBottomPages(), Is.EqualTo(BottomPages));
    }

    [Test]
    public void Only_messages_are_counted_when_spam_is_deleted()
    {
        SaveMessages(deleteSpam: true);

        Assert.That(GetBadges(), Is.EqualTo(["3", "1", null, null]));
    }

    [Test]
    public void Spam_is_counted_when_it_is_not_deleted()
    {
        SaveMessages(deleteSpam: false);

        Assert.That(GetBadges(), Is.EqualTo(["2/3", "0/1", null, null]));
    }

    [Test]
    public void Number_of_spam_follows_the_settings_and_the_rules()
    {
        SaveMessages(deleteSpam: true);

        application.Services.Settings.Update(settings => settings with { DeleteSpam = false });
        Assert.That(GetBadges()[0], Is.EqualTo("2/3"));

        var rule = application.AddRule(MailField.Subject, MatchOperator.Exact, "Invoice");
        Assert.That(GetBadges()[0], Is.EqualTo("3/3"));

        application.Services.Rules.Delete([rule]);
        Assert.That(GetBadges()[0], Is.EqualTo("2/3"));

        application.Services.Rules.AddTrustedSender("shop.example");
        Assert.That(GetBadges()[0], Is.EqualTo("1/3"));

        application.Services.Settings.Update(settings => settings with { DeleteSpam = true });
        Assert.That(GetBadges()[0], Is.EqualTo("3"));
    }

    /// <summary>Two of three messages in the folder with spam match the rule.</summary>
    private void SaveMessages(bool deleteSpam)
    {
        application.Services.Vault.Create("correct horse");
        application.Services.Settings.Update(settings => settings with { DeleteSpam = deleteSpam });
        application.AddRule(MailField.Subject, MatchOperator.Exact, "Offer");
        application.Services.Mail.Save(Home.Id, new MailCache
        {
            Spam = new FolderCache
            {
                Messages =
                [
                    TestApplication.CreateMessage(1),
                    TestApplication.CreateMessage(2, "news@shop.example"),
                    TestApplication.CreateMessage(3, subject: "Invoice"),
                ],
            },
            Inbox = new FolderCache { Messages = [TestApplication.CreateMessage(4, subject: "Holidays")] },
        });
        main = new MainViewModel(application.Services, application.Dialogs, restart: () => { });
    }

    private List<string?> GetBadges() => [.. main.Items.SelectMany(item => item.Children).Select(item => item.Badge)];

    private void SetAccounts(params MailAccount[] accounts) =>
        application.Services.Settings.Update(settings => settings with { Accounts = accounts });

    private IEnumerable<string> GetTitles(bool isAtBottom) =>
        main.Items.Where(item => item.IsAtBottom == isAtBottom).Select(item => item.Title);

    private IEnumerable<Type> GetBottomPages() => main.Items.Where(item => item.IsAtBottom).Select(item => item.Page!.GetType());
}
