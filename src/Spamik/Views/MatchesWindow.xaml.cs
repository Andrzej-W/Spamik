using System.ComponentModel;
using DevExpress.Xpf.Core;
using Spamik.Shared.ViewModels;

namespace Spamik.Views;

/// <summary>Messages that match the edited rule.</summary>
internal sealed partial class MatchesWindow : ThemedWindow, IPlacedWindow
{
    private readonly MatchesViewModel matches;

    public MatchesWindow(MatchesViewModel matches)
    {
        this.matches = matches;
        DataContext = matches;
        InitializeComponent();
    }

    public void SavePlacement() =>
        this.SavePlacement(matches.Settings, (current, placement) => current with { MatchesWindow = placement });

    protected override void OnClosing(CancelEventArgs e)
    {
        SavePlacement();
        base.OnClosing(e);
    }
}
