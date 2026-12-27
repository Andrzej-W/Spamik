using DevExpress.Mvvm.CodeGenerators;
using Markdig.Syntax;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>
/// Help for the page that the user sees. Its window stays open until the user closes it, and its text changes together
/// with the page.
/// </summary>
[GenerateViewModel]
internal sealed partial class HelpViewModel
{
    private object? displayedPage;

    [GenerateProperty]
    private bool isOpen;

    [GenerateProperty]
    private MarkdownDocument? text;

    /// <summary>Occurs when the user asks for help, also when it is already open.</summary>
    public event EventHandler? Requested;

    /// <summary>Sets the page whose help is displayed.</summary>
    public void Follow(object? page)
    {
        displayedPage = page;
        Refresh();
    }

    public void Open()
    {
        IsOpen = true;
        Requested?.Invoke(this, EventArgs.Empty);
    }

    private static string GetTopic(object page) => page switch
    {
        MessagesViewModel => "Messages",
        RulesViewModel => "Rules",
        TrustedSendersViewModel => "TrustedSenders",
        HistoryViewModel => "History",
        AccountsViewModel => "Accounts",
        SettingsViewModel => "Settings",
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, null),
    };

    private void OnIsOpenChanged() => Refresh();

    /// <summary>The files are read only when the user can see them.</summary>
    private void Refresh()
    {
        if (IsOpen && displayedPage is not null)
        {
            Text = HelpText.Load(GetTopic(displayedPage));
        }
    }
}
