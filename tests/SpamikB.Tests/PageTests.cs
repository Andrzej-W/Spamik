using Bunit;
using DevExpress.Blazor;
using DevExpress.Blazor.Navigation.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Spamik.Core.Model;
using Spamik.Shared.Resources;
using Spamik.Shared.Tests;
using Spamik.Shared.ViewModels;
using SpamikB.Components;
using SpamikB.Components.Dialogs;
using SpamikB.Services;

namespace SpamikB.Tests;

/// <summary>Displays the page of the main window without a browser.</summary>
internal sealed class PageTests : IAsyncDisposable
{
    private static readonly MailAccount Account = new() { Name = "Home", UserName = "anna@example.com" };

    private readonly TestApplication application = new();
    private readonly BlazorDialogs dialogs = new() { IsWindowDisplayed = () => true };
    private readonly BunitContext context = new();
    private MainViewModel main = null!;

    private MessagesViewModel Messages => (MessagesViewModel)main.CurrentPage!;

    /// <summary>Unlike the constructor, this method already works in the language selected by the test.</summary>
    [SetUp]
    public void CreateServices()
    {
        application.Services.Vault.Create("correct horse");
        application.Services.Settings.Update(settings => settings with { Accounts = [Account] });
        var spam = new FolderCache { Messages = [TestApplication.CreateMessage(1), TestApplication.CreateMessage(2, subject: "Invoice")] };
        application.Services.Mail.Save(Account.Id, new MailCache { Spam = spam });
        application.AddRule(MailField.Subject, MatchOperator.Exact, "Offer");
        main = new MainViewModel(application.Services, dialogs, restart: () => { });

        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.JSInterop.Setup<PageSize>(PagePlacement.PageSizeFunction).SetResult(new(1000, 800));
        context.Services.AddDevExpressBlazor();
        context.Services.AddSingleton(main);
        context.Services.AddSingleton(dialogs);
        context.Services.AddSingleton(application.Services.Settings);
    }

    public async ValueTask DisposeAsync()
    {
        await context.DisposeAsync();
        await application.DisposeAsync();
    }

    [Test]
    [SetUICulture("en")]
    public void Every_page_is_displayed_in_English() => CheckPages("Settings");

    [Test]
    [SetUICulture("pl")]
    public void Every_page_is_displayed_in_Polish() => CheckPages("Ustawienia");

    [Test]
    public void Opened_page_stays_in_the_document()
    {
        var app = context.Render<App>();

        app.InvokeAsync(() => main.SelectedItem = main.Items.First(item => item.Page is RulesViewModel));

        Assert.That(app.FindAll("main").Select(page => page.HasAttribute("hidden")), Is.EqualTo([true, false]));
    }

    [Test]
    public void Commands_of_the_rule_editor_follow_the_edited_rule()
    {
        var app = context.Render<App>();
        app.InvokeAsync(() => Messages.CurrentRow = Messages.Rows.Single(row => row.RuleNumbers == "1"));
        Assert.That(IsEnabled(app, Strings.SaveChanges), Is.False);

        app.InvokeAsync(() => Messages.Editor.Conditions[0].Value = "Offers");

        Assert.That(IsEnabled(app, Strings.SaveChanges), Is.True);
        Assert.That(IsEnabled(app, Strings.DiscardChanges), Is.True);
    }

    [Test]
    public async Task Theme_is_selected_on_the_page_with_settings()
    {
        var app = context.Render<App>();
        await app.InvokeAsync(() => main.SelectedItem = main.Items.First(item => item.Page is SettingsViewModel));
        var list = app.FindComponent<DxComboBox<Option<InterfaceTheme>, InterfaceTheme>>();
        Assert.That(list.Instance.Value, Is.EqualTo(InterfaceTheme.Windows));

        await app.InvokeAsync(() => list.Instance.ValueChanged.InvokeAsync(InterfaceTheme.Dark));

        Assert.That(application.Services.Settings.Current.Theme, Is.EqualTo(InterfaceTheme.Dark));
        Assert.That(list.Instance.Value, Is.EqualTo(InterfaceTheme.Dark));
    }

    [Test]
    public void Help_button_displays_the_text_for_the_current_page()
    {
        var app = context.Render<App>();
        var button = app.FindComponents<DxToolbarItem>().Single(item => item.Instance.Text == Strings.Help);
        Assert.That(app.FindComponent<HelpWindow>().FindComponent<DxWindow>().Instance.Visible, Is.False);

        app.InvokeAsync(() => { _ = button.Instance.Click.InvokeAsync(); });
        app.InvokeAsync(() => main.SelectedItem = main.Items.First(item => item.Page is RulesViewModel));

        Assert.That(app.FindComponent<HelpWindow>().FindComponent<DxWindow>().Instance.Visible, Is.True);
        Assert.That(app.Find(".help h1").TextContent, Is.EqualTo(Strings.NavRules));
    }

    [Test]
    public async Task Position_of_the_help_window_is_saved()
    {
        var window = context.Render<HelpWindow>().FindComponent<DxWindow>();

        await window.InvokeAsync(() => window.Instance.DragCompleted.InvokeAsync(new Drag(new Point(30, 40))));

        var saved = application.Services.Settings.Current.HelpWindow!;
        Assert.That((saved.Left, saved.Top), Is.EqualTo((30.0, 40.0)));
    }

    [Test]
    public async Task Position_and_size_of_the_window_with_matches_are_saved_and_restored()
    {
        var app = context.Render<App>();
        var window = await ShowMatchesAsync(app);
        Assert.That((window.PositionX, window.PositionY, window.Width, window.Height), Is.EqualTo((20, 160, "960px", "480px")));

        await app.InvokeAsync(() => window.DragCompleted.InvokeAsync(new PopupDrag(new Point(30, 40))));
        await app.InvokeAsync(() => window.ResizeCompleted.InvokeAsync(new PopupResize(new Size(700, 300))));
        await app.InvokeAsync(() => dialogs.Close(dialogs.Open[0], isAccepted: true));

        window = await ShowMatchesAsync(app);
        Assert.That((window.PositionX, window.PositionY, window.Width, window.Height), Is.EqualTo((30, 40, "700px", "300px")));
        Assert.That(
            application.Services.Settings.Current.MatchesWindow, Is.EqualTo(new WindowPlacement(30, 40, 700, 300, IsMaximized: false)));
    }

    [Test]
    public async Task Width_of_the_navigation_pane_is_saved_and_restored()
    {
        var app = context.Render<App>();
        Assert.That(GetNavigationStyle(app), Does.Contain("flex-basis:16rem"));

        await DragNavigationBorderAsync(app, "312.4px");

        Assert.That(application.Services.Settings.Current.NavigationWidth, Is.EqualTo(312));
        Assert.That(GetNavigationStyle(app), Does.Contain("flex-basis:312px"));
        Assert.That(GetNavigationStyle(context.Render<App>()), Does.Contain("flex-basis:312px"));
    }

    [Test]
    public async Task Navigation_pane_leaves_space_for_the_page()
    {
        var app = context.Render<App>();

        await DragNavigationBorderAsync(app, "900px");

        Assert.That(application.Services.Settings.Current.NavigationWidth, Is.EqualTo(472), "The page of the test is 1000 px wide");
        Assert.That(GetNavigationStyle(app), Does.Contain("flex-basis:472px"));
    }

    [Test]
    public async Task Every_table_has_its_own_saved_layout()
    {
        var app = context.Render<App>();
        await ShowMatchesAsync(app);

        foreach (var item in main.Items.Where(item => item.Page is not null))
        {
            await app.InvokeAsync(() => main.SelectedItem = item);
        }

        Assert.That(
            app.FindComponents<Table>().Select(table => table.Instance.LayoutName),
            Is.EquivalentTo(["Messages", "Rules", "History", "Accounts", "Matches"]));
    }

    [Test]
    public async Task Only_rows_of_accounts_can_be_dragged()
    {
        var work = new MailAccount { Name = "Work", UserName = "anna@work.example" };
        application.Services.Settings.Update(settings => settings with { Accounts = [Account, work] });
        var app = context.Render<App>();
        foreach (var item in main.Items.Where(item => item.Page is not null))
        {
            await app.InvokeAsync(() => main.SelectedItem = item);
        }

        var table = app.FindComponents<Table>().Single(table => table.FindComponent<DxGrid>().Instance.AllowDragRows);
        Assert.That(table.Instance.LayoutName, Is.EqualTo("Accounts"));

        var move = new RowMove(table.Instance.Rows[1], table.Instance.Rows[0], IsAfter: false);
        await app.InvokeAsync(() => table.Instance.RowMoved.InvokeAsync(move));

        Assert.That(table.Instance.Rows.Cast<AccountRow>().Select(row => row.Name), Is.EqualTo(["Work", "Home"]));
        Assert.That(application.Services.Settings.Current.Accounts.Select(account => account.Name), Is.EqualTo(["Work", "Home"]));
    }

    [Test]
    public async Task Question_is_displayed_until_the_user_answers()
    {
        var app = context.Render<App>();
        Assert.That(dialogs.IsPageReady, Is.True);

        Task<bool>? answer = null;
        await app.InvokeAsync(() => { answer = dialogs.ConfirmAsync("Delete the rule?"); });
        var message = app.FindComponent<DxMessageBox>();
        await app.InvokeAsync(() => message.Instance.Closed.InvokeAsync(true));

        Assert.That(await answer!, Is.True);
        Assert.That(app.FindComponents<DxMessageBox>(), Is.Empty);
    }

    [Test]
    public void Only_mail_servers_are_in_the_scrolled_part_of_the_navigation()
    {
        var app = context.Render<App>();

        Assert.That(
            app.FindAll(".navigation-top .navigation-text").Select(item => item.TextContent),
            Is.EqualTo([Account.Name, Strings.FolderSpam, Strings.FolderInbox]));
        Assert.That(
            app.FindAll(".navigation-text").Select(item => item.TextContent).Skip(3),
            Is.EqualTo(main.Items.Where(item => item.IsAtBottom).Select(item => item.Title)));
    }

    [Test]
    public void Error_in_the_navigation_leaves_the_page_working()
    {
        Break<Navigation>();

        var app = context.Render<App>();

        Assert.That(app.Markup, Does.Contain(Strings.DisplayFailed));
        Assert.That(app.FindAll("main h1"), Has.Count.EqualTo(1));
        Assert.That(dialogs.IsPageReady, Is.True);
    }

    [Test]
    public async Task Error_in_the_shell_leaves_dialogs_working()
    {
        Break<Shell>();

        var app = context.Render<App>();
        await app.InvokeAsync(() => { _ = dialogs.ConfirmAsync("Delete the rule?"); });

        Assert.That(app.Markup, Does.Contain(Strings.DisplayFailed));
        Assert.That(app.FindComponents<DxMessageBox>(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Error_in_a_dialog_closes_it_and_leaves_the_page_working()
    {
        Break<MessageDialog>();
        var app = context.Render<App>();

        Task<bool>? answer = null;
        await app.InvokeAsync(() => { answer = dialogs.ConfirmAsync("Delete the rule?"); });

        Assert.That(await answer!.WaitAsync(TimeSpan.FromSeconds(10)), Is.False);
        Assert.That(dialogs.Open, Is.Empty);
        Assert.That(app.Markup, Does.Not.Contain(Strings.DisplayFailed));
        Assert.That(app.FindAll("main h1"), Has.Count.EqualTo(1));
    }

    /// <summary>Replaces a component with one that cannot be displayed.</summary>
    private void Break<TComponent>()
        where TComponent : IComponent
    {
        RenderFragment broken = _ => throw new InvalidOperationException("Broken component");
        context.ComponentFactories.AddStub<TComponent>(broken);
    }

    private void CheckPages(string settingsTitle)
    {
        var app = context.Render<App>();
        foreach (var item in main.Items.SelectMany(item => item.Children.Prepend(item)).Where(item => item.CanSelect).ToList())
        {
            app.InvokeAsync(() => main.SelectedItem = item);

            var page = app.Find("main:not([hidden])");
            Assert.That(page.QuerySelector("h1")?.TextContent, Does.Contain(item.Title), item.Title);
        }

        Assert.That(app.FindAll("h1").Select(title => title.TextContent.Trim()), Does.Contain(settingsTitle));
    }

    private static string GetNavigationStyle(IRenderedComponent<App> app) =>
        app.Find(".navigation-splitter > dxbl-splitter-pane").GetAttribute("data-dx-style")!.Replace(" ", "", StringComparison.Ordinal);

    private static Task DragNavigationBorderAsync(IRenderedComponent<App> app, string size) =>
        app.Find(".navigation-splitter > dxbl-splitter-separator").TriggerEventAsync(
            "ondxbl-splitter.separator-dragged", new SplitterSeparatorDraggedEventArgs { PrevPaneSize = size });

    /// <summary>Displays messages that match the saved rule, like the button in its editor.</summary>
    private async Task<DxPopup> ShowMatchesAsync(IRenderedComponent<App> app)
    {
        await app.InvokeAsync(() => Messages.CurrentRow = Messages.Rows.Single(row => row.RuleNumbers == "1"));
        await app.InvokeAsync(() => Messages.Editor.ShowMatchesCommand.Execute(null));
        return app.FindComponent<MatchesDialog>().FindComponent<DxPopup>().Instance;
    }

    private static bool IsEnabled(IRenderedComponent<App> app, string text) =>
        app.FindComponents<DxButton>().Single(button => button.Instance.Text == text).Instance.Enabled;

    private sealed class Drag(Point end) : WindowDragCompletedEventArgs(null!, CancellationToken.None, Point.Empty, end);

    private sealed class PopupDrag(Point end) : PopupDragCompletedEventArgs(null!, CancellationToken.None, Point.Empty, end);

    private sealed class PopupResize(Size size) : PopupResizeCompletedEventArgs(null!, CancellationToken.None, size);
}
