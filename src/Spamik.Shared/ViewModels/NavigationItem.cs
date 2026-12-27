using System.Collections.ObjectModel;
using DevExpress.Mvvm.CodeGenerators;

namespace Spamik.Shared.ViewModels;

/// <summary>Item of the navigation pane.</summary>
/// <param name="title">Displayed name.</param>
/// <param name="icon">Name of an icon from the DevExpress library.</param>
/// <param name="page">Page displayed after the item is selected, or <see langword="null"/> for a group.</param>
[GenerateViewModel]
internal sealed partial class NavigationItem(string title, string icon, object? page = null)
{
    [GenerateProperty]
    private string title = title;

    /// <summary>Number of messages, also with the number of spam in front of it, or a warning sign.</summary>
    [GenerateProperty]
    private string? badge;

    [GenerateProperty]
    private bool hasError;

    public string Icon { get; } = icon;

    public object? Page { get; } = page;

    public bool CanSelect => Page is not null;

    /// <summary>
    /// Mail servers and their folders are at the top of the pane and can be scrolled. The other items are at the bottom and are
    /// always visible.
    /// </summary>
    public bool IsAtBottom => Page is not (null or FolderPage);

    public ObservableCollection<NavigationItem> Children { get; } = [];
}
