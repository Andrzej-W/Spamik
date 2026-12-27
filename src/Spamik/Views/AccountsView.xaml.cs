using System.Windows.Controls;
using DevExpress.Xpf.Core;
using Spamik.Shared.ViewModels;

namespace Spamik.Views;

/// <summary>List of mail accounts. The user can drag its rows to change their order.</summary>
internal sealed partial class AccountsView : UserControl
{
    /// <summary>Place where the user dropped a row, until the end of the drag.</summary>
    private (AccountRow? Target, bool IsAfter)? drop;

    public AccountsView() => InitializeComponent();

    private void OnDropRecord(object sender, DropRecordEventArgs e)
    {
        e.Handled = true;
        if (!e.IsFromOutside)
        {
            drop = (e.TargetRecord as AccountRow, e.DropPosition == DropPosition.After);
        }
    }

    /// <summary>
    /// Leaves the change of the order to the view model. Without this method the table would change its list by itself.
    /// </summary>
    private void OnCompleteRecordDragDrop(object sender, CompleteRecordDragDropEventArgs e)
    {
        e.Handled = true;
        if (drop is var (target, isAfter) && e.Records is [AccountRow row])
        {
            ((AccountsViewModel)DataContext).Move(row, target, isAfter);
        }

        drop = null;
    }
}
