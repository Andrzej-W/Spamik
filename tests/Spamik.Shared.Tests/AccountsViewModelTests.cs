using Spamik.Core.Model;
using Spamik.Shared.ViewModels;

namespace Spamik.Shared.Tests;

internal sealed class AccountsViewModelTests : IAsyncDisposable
{
    private readonly TestApplication application = new();
    private readonly AccountsViewModel accounts;

    public AccountsViewModelTests()
    {
        application.Services.Settings.Update(settings => settings with
        {
            Accounts = [.. "ABCD".Select(letter => new MailAccount { Name = $"{letter}", UserName = $"{letter}" })],
        });
        accounts = new AccountsViewModel(application.Services, application.Dialogs);
    }

    private string SavedOrder => string.Concat(application.Services.Settings.Current.Accounts.Select(account => account.Name));

    private string DisplayedOrder => string.Concat(accounts.Rows.Select(row => row.Name));

    public ValueTask DisposeAsync() => application.DisposeAsync();

    [TestCase("A", "C", false, "BACD")]
    [TestCase("A", "C", true, "BCAD")]
    [TestCase("D", "A", false, "DABC")]
    [TestCase("D", "B", true, "ABDC")]
    [TestCase("B", null, false, "ACDB")]
    [TestCase("B", "A", true, "ABCD")]
    [TestCase("B", "B", true, "ABCD")]
    public void Dragged_account_is_moved_next_to_another_one(string moved, string? target, bool isAfter, string expected)
    {
        accounts.CurrentRow = Find("C");

        accounts.Move(Find(moved), target is null ? null : Find(target), isAfter);

        Assert.That(SavedOrder, Is.EqualTo(expected));
        Assert.That(DisplayedOrder, Is.EqualTo(expected));
        Assert.That(accounts.CurrentRow!.Name, Is.EqualTo(moved));
    }

    [Test]
    public void Account_dropped_at_the_same_place_is_not_saved_again()
    {
        var saved = application.Services.Settings.Current;

        accounts.Move(Find("B"), Find("C"), isAfter: false);

        Assert.That(application.Services.Settings.Current, Is.SameAs(saved));
    }

    [Test]
    public void Buttons_move_the_selected_account_by_one_place()
    {
        accounts.CurrentRow = Find("B");

        accounts.MoveDownCommand.Execute(null);
        Assert.That(SavedOrder, Is.EqualTo("ACBD"));

        accounts.MoveUpCommand.Execute(null);
        accounts.MoveUpCommand.Execute(null);
        Assert.That(DisplayedOrder, Is.EqualTo("BACD"));
        Assert.That(accounts.MoveUpCommand.CanExecute(null), Is.False);
    }

    [Test]
    public void Deleted_account_is_no_longer_selected()
    {
        accounts.CurrentRow = Find("B");

        application.Services.Settings.Update(settings => settings with
        {
            Accounts = [.. settings.Accounts.Where(account => account.Name != "B")],
        });

        Assert.That(DisplayedOrder, Is.EqualTo("ACD"));
        Assert.That(accounts.CurrentRow, Is.Null);
    }

    private AccountRow Find(string name) => accounts.Rows.Single(row => row.Name == name);
}
